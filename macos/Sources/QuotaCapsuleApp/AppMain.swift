// Copyright (c) 2026 imgold2023-dot
// SPDX-License-Identifier: MIT

import AppKit
import SwiftUI
import QuotaCapsuleCore

private final class FloatingNotchPanel: NSPanel {
    var onDrop: ((CGPoint) -> Void)?
    var onDoubleClick: (() -> Void)?
    private var grabOffset: CGPoint?
    private var didDrag = false

    // 在窗口层处理整颗胶囊，避免文字、进度条或 SwiftUI 手势截走拖动。
    override func sendEvent(_ event: NSEvent) {
        switch event.type {
        case .leftMouseDown:
            grabOffset = CGPoint(x: event.locationInWindow.x - frame.width / 2, y: event.locationInWindow.y - frame.height / 2)
            didDrag = false
        case .leftMouseDragged:
            guard let offset = grabOffset else { return }
            let mouse = convertPoint(toScreen: event.locationInWindow)
            let center = CGPoint(x: mouse.x - offset.x, y: mouse.y - offset.y)
            guard didDrag || hypot(center.x - frame.midX, center.y - frame.midY) >= 3 else { return }
            didDrag = true
            guard let target = NSScreen.screens.first(where: { $0.frame.contains(mouse) }) ?? screen else { return }
            setFrameOrigin(FloatingNotchPlacement.origin(center: center, size: frame.size, in: target.visibleFrame))
        case .leftMouseUp:
            guard grabOffset != nil else { return }
            grabOffset = nil
            if didDrag {
                onDrop?(CGPoint(x: frame.midX, y: frame.midY))
            } else if event.clickCount == 2 {
                onDoubleClick?()
            }
        default:
            super.sendEvent(event)
        }
    }
}

@MainActor
final class AppController: NSObject, NSApplicationDelegate, NSWindowDelegate, ObservableObject {
    @Published var prefs: MacCapsulePrefs = MacCapsulePrefs.load()
    @Published var snapshots: [HostClient: QuotaSnapshot] = [:]
    @Published var burnMinutes: [String: Int] = [:]
    @Published var updateStatusText: String? = nil

    private let service = LiveQuotaService()
    private let burnTracker = BurnRateTracker()
    private var statusItem: NSStatusItem?
    private var popover: NSPopover?
    private var notchPanel: NSPanel?
    private var pollTimer: Timer?

    func applicationDidFinishLaunching(_ notification: Notification) {
        I18n.applyPreference(prefs.languagePreference)
        NSApp.setActivationPolicy(.accessory)
        setupMenuBar()
        setupFloatingNotchPanel()
        refreshAllClients()

        pollTimer = Timer.scheduledTimer(withTimeInterval: 45, repeats: true) { [weak self] _ in
            Task { @MainActor in
                self?.refreshAllClients()
            }
        }

        // 启动每 6 小时后台静默自动更新（SHA256 强校验 + 原子替换 .app + 自动重启）
        MacAutoUpdater.shared.startBackgroundSchedule {
            NSApp.terminate(nil)
        }
    }

    private func setupMenuBar() {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.image = MenuBarIconRenderer.renderIcon(percent: nil)
        item.button?.imagePosition = .imageLeading
        item.button?.action = #selector(togglePopover(_:))
        item.button?.target = self
        statusItem = item

        let pop = NSPopover()
        pop.behavior = .transient
        pop.contentViewController = NSHostingController(rootView: PopoverRootView(controller: self))
        popover = pop
    }

    private func setupFloatingNotchPanel() {
        let panel = FloatingNotchPanel(
            contentRect: NSRect(x: 0, y: 0, width: 340, height: 48),
            styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.level = .statusBar
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        panel.hasShadow = false
        panel.contentView = NSHostingView(rootView: FloatingNotchRootView(controller: self))
        panel.onDrop = { [weak self] center in
            self?.prefs.floatingNotchCenter = center
            self?.prefs.save()
        }
        panel.onDoubleClick = { [weak self] in
            guard let self else { return }
            self.selectStyle(self.prefs.visualStyle.next)
        }
        notchPanel = panel
        panel.delegate = self
        restoreNotchPosition()
        if prefs.showFloatingNotch {
            panel.orderFrontRegardless()
        }
    }

    private func restoreNotchPosition() {
        let center = prefs.floatingNotchCenter
        let savedScreen = center.flatMap { point in NSScreen.screens.first { $0.frame.contains(point) } }
        guard let panel = notchPanel, let screen = savedScreen ?? NSScreen.main else { return }
        let origin = FloatingNotchPlacement.origin(
            center: savedScreen == nil ? nil : center, size: panel.frame.size, in: screen.visibleFrame)
        panel.setFrameOrigin(origin)
    }

    func windowDidResize(_ notification: Notification) {
        restoreNotchPosition()
    }

    func applicationDidChangeScreenParameters(_ notification: Notification) {
        restoreNotchPosition()
    }

    @objc private func togglePopover(_ sender: AnyObject?) {
        guard let pop = popover, let btn = statusItem?.button else { return }
        if pop.isShown {
            pop.performClose(sender)
        } else {
            pop.show(relativeTo: btn.bounds, of: btn, preferredEdge: .minY)
        }
    }

    func selectClient(_ client: HostClient) {
        prefs.activeClient = client
        prefs.save()
        updateMenuBarVisual()
    }

    func toggleLanguage() {
        let nextIsZh = !I18n.isChinese
        prefs.languagePreference = nextIsZh ? "zh" : "en"
        I18n.applyPreference(prefs.languagePreference)
        prefs.save()
        refreshAllClients()
    }

    func selectStyle(_ style: MacVisualStyle) {
        prefs.visualStyle = style
        prefs.save()
    }

    func toggleFloatingNotch() {
        prefs.showFloatingNotch.toggle()
        prefs.save()
        if prefs.showFloatingNotch {
            restoreNotchPosition()
            notchPanel?.orderFrontRegardless()
        } else {
            notchPanel?.orderOut(nil)
        }
    }

    func currentSnapshot() -> QuotaSnapshot {
        return snapshots[prefs.activeClient] ?? QuotaSnapshot(client: prefs.activeClient, ok: false, error: I18n.t("同步中...", "Syncing..."))
    }

    func currentSubscriptionInfo() -> SubscriptionExpiryInfo {
        return SubscriptionExpiryFormatter.evaluate(
            client: prefs.activeClient,
            snapshot: snapshots[prefs.activeClient],
            prefs: prefs
        )
    }

    func saveManualSubscription(dateString: String, monthlyAutoRoll: Bool) {
        SubscriptionExpiryFormatter.setManualEntry(
            prefs: &prefs,
            client: prefs.activeClient,
            expiryDate: dateString,
            monthlyAutoRoll: monthlyAutoRoll
        )
        prefs.save()
        objectWillChange.send()
    }

    func clearManualSubscription() {
        SubscriptionExpiryFormatter.removeManualEntry(prefs: &prefs, client: prefs.activeClient)
        prefs.save()
        objectWillChange.send()
    }

    func refreshAllClients() {
        let svc = self.service
        DispatchQueue.global(qos: .utility).async {
            var nextMap: [HostClient: QuotaSnapshot] = [:]
            for c in HostClient.allCases {
                nextMap[c] = svc.fetch(client: c)
            }
            DispatchQueue.main.async { [weak self] in
                guard let self = self else { return }
                self.snapshots = nextMap
                for (c, snap) in nextMap {
                    self.burnTracker.record(client: c, snapshot: snap)
                }
                self.recomputeBurnMinutes()
                self.updateMenuBarVisual()
            }
        }
    }

    private func recomputeBurnMinutes() {
        var map: [String: Int] = [:]
        let snap = currentSnapshot()
        for p in snap.pools {
            if let mins = burnTracker.estimatedMinutesToEmpty(client: prefs.activeClient, poolId: p.id) {
                map[p.id] = mins
            }
        }
        burnMinutes = map
    }

    func checkForUpdates() {
        updateStatusText = I18n.t("检查更新中...", "Checking...")
        MacAutoUpdater.shared.checkAndInstallIfNeeded(
            silent: false,
            onBeforeExit: {
                NSApp.terminate(nil)
            },
            completion: { [weak self] outcome in
                DispatchQueue.main.async {
                    guard let self = self else { return }
                    switch outcome {
                    case .upToDate(let cur):
                        self.updateStatusText = I18n.t("已是最新 v\(cur)", "Up to date v\(cur)")
                    case .updatedAndRestarting(let ver):
                        self.updateStatusText = I18n.t("已更新至 v\(ver)，重启中...", "Updated to v\(ver)...")
                    case .availableNotAppBundle(let ver):
                        self.updateStatusText = I18n.t("发现新版本 v\(ver)", "v\(ver) available")
                        if let url = URL(string: "\(AppInfo.githubRepoUrl)/releases/latest") {
                            NSWorkspace.shared.open(url)
                        }
                    case .skippedBusy:
                        self.updateStatusText = I18n.t("正在更新中...", "Updating...")
                    case .failed:
                        self.updateStatusText = I18n.t("检查失败，请稍后重试", "Update check failed")
                    }
                    DispatchQueue.main.asyncAfter(deadline: .now() + 4.5) { [weak self] in
                        self?.updateStatusText = nil
                    }
                }
            }
        )
    }

    private func updateMenuBarVisual() {
        guard let btn = statusItem?.button else { return }
        let snap = currentSnapshot()
        let low = snap.lowestRemainingPercent
        btn.image = MenuBarIconRenderer.renderIcon(percent: low)
        if let low = low {
            btn.title = " \(low)%"
        } else {
            btn.title = ""
        }
    }
}

struct FloatingNotchRootView: View {
    @ObservedObject var controller: AppController

    var body: some View {
        let snap = controller.currentSnapshot()
        let firstReset = snap.pools.compactMap { $0.resetAtIso }.first
        let cd = ResetTimeFormatter.formatCountdown(iso: firstReset)
        let subInfo = controller.currentSubscriptionInfo()
        CompactNotchCapsuleView(
            style: controller.prefs.visualStyle,
            snapshot: snap,
            countdownText: cd,
            expiryWarning: subInfo
        )
            .fixedSize()
            .padding(1)
    }
}

struct PopoverRootView: View {
    @ObservedObject var controller: AppController

    var body: some View {
        ExpandedNotchCardView(
            activeClient: controller.prefs.activeClient,
            activeStyle: controller.prefs.visualStyle,
            snapshot: controller.currentSnapshot(),
            burnMinutesByPool: controller.burnMinutes,
            subscriptionInfo: controller.currentSubscriptionInfo(),
            manualSubscription: SubscriptionExpiryFormatter.getManualEntry(prefs: controller.prefs, client: controller.prefs.activeClient),
            updateStatusText: controller.updateStatusText,
            isChinese: I18n.isChinese,
            onSelectClient: { controller.selectClient($0) },
            onSelectStyle: { controller.selectStyle($0) },
            onToggleLanguage: { controller.toggleLanguage() },
            onSaveManualSubscription: { dateStr, roll in controller.saveManualSubscription(dateString: dateStr, monthlyAutoRoll: roll) },
            onClearManualSubscription: { controller.clearManualSubscription() },
            onRefresh: { controller.refreshAllClients() },
            onToggleFloating: { controller.toggleFloatingNotch() },
            onCheckUpdate: { controller.checkForUpdates() },
            onQuit: { NSApp.terminate(nil) }
        )
        .padding(8)
    }
}

/// 云端真 Mac 2x 视觉核图导出器（用于 GitHub Actions 自动渲染视觉验收图）
@MainActor
enum CloudPreviewRenderer {
    static func renderAll(to outputDir: String) throws {
        let dirURL = URL(fileURLWithPath: outputDir, isDirectory: true)
        try FileManager.default.createDirectory(at: dirURL, withIntermediateDirectories: true)

        let now = Date()
        let resetIn3h = ISO8601DateFormatter().string(from: now.addingTimeInterval(3 * 3600 + 18 * 60))
        let resetIn5d = ISO8601DateFormatter().string(from: now.addingTimeInterval(5 * 86400 + 4 * 3600))
        let demoSnap = QuotaSnapshot(
            client: .antigravity,
            ok: true,
            pools: [
                QuotaPool(id: "gemini", name: "Gemini", remainingPercent: 86, status: "ok", secondaryNote: "Pro", resetAtIso: resetIn3h),
                QuotaPool(id: "claude", name: "Claude", remainingPercent: 34, status: "warn", secondaryNote: "Sonnet", resetAtIso: resetIn5d)
            ]
        )

        let showcaseView = VStack(alignment: .leading, spacing: 26) {
            VStack(alignment: .leading, spacing: 4) {
                Text("Quota Capsule · macOS Exclusive Preview")
                    .font(.system(size: 20, weight: .bold, design: .rounded))
                    .foregroundColor(.white)
                Text("3 Signature macOS Styles + Expanded Liquid Glass Card + Live Menu Bar Rings (Rendered on Cloud macOS)")
                    .font(.system(size: 12, weight: .medium))
                    .foregroundColor(Color.white.opacity(0.6))
            }

            HStack(alignment: .top, spacing: 30) {
                // 左侧：3 套 Mac 专属紧凑悬浮风格 + 6 档 Menu Bar 圆环
                VStack(alignment: .leading, spacing: 20) {
                    styleBlock("1. Dynamic Notch (Mac Signature)", CompactNotchCapsuleView(style: .dynamicNotch, snapshot: demoSnap, countdownText: "3h 18m", isChinese: false))
                    styleBlock("2. Apple Glass (Liquid Frosted)", CompactNotchCapsuleView(style: .appleGlass, snapshot: demoSnap, isChinese: false))
                    styleBlock("3. Pro HUD (Studio Precision LED)", CompactNotchCapsuleView(style: .proHud, snapshot: demoSnap, isChinese: false))

                    VStack(alignment: .leading, spacing: 8) {
                        Text("4. Live Menu Bar Quota Rings (100% → 0%)")
                            .font(.system(size: 11.5, weight: .semibold, design: .rounded))
                            .foregroundColor(Color.white.opacity(0.75))
                        HStack(spacing: 16) {
                            ForEach([100, 96, 65, 35, 12, 0], id: \.self) { pct in
                                VStack(spacing: 5) {
                                    Image(nsImage: MenuBarIconRenderer.renderIcon(percent: pct, size: 28))
                                    Text("\(pct)%")
                                        .font(.system(size: 10, weight: .semibold, design: .monospaced))
                                        .foregroundColor(Color.white.opacity(0.8))
                                }
                            }
                        }
                        .padding(.horizontal, 14)
                        .padding(.vertical, 10)
                        .background(RoundedRectangle(cornerRadius: 12).fill(Color.white.opacity(0.06)))
                    }
                }

                // 右侧：展开态全景毛玻璃卡（中文版）
                VStack(alignment: .leading, spacing: 8) {
                    Text("Expanded Notch Card (ZH-CN)")
                        .font(.system(size: 11.5, weight: .semibold, design: .rounded))
                        .foregroundColor(Color.white.opacity(0.75))
                    ExpandedNotchCardView(
                        activeClient: .antigravity,
                        activeStyle: .dynamicNotch,
                        snapshot: demoSnap,
                        burnMinutesByPool: ["claude": 48],
                        subscriptionInfo: SubscriptionExpiryInfo(
                            client: .antigravity,
                            hasExpiry: true,
                            daysRemaining: 6,
                            targetDateString: "2027-01-06",
                            isManual: true,
                            monthlyAutoRoll: true,
                            planName: "Pro",
                            severity: "normal",
                            showCapsuleBadge: false,
                            detailText: "剩 6 天到期",
                            badgeText: ""
                        ),
                        isChinese: true
                    )
                }
            }
        }
        .padding(32)
        .background(
            LinearGradient(
                colors: [
                    Color(red: 0.047, green: 0.059, blue: 0.094),
                    Color(red: 0.082, green: 0.106, blue: 0.173),
                    Color(red: 0.043, green: 0.055, blue: 0.086)
                ],
                startPoint: .topLeading,
                endPoint: .bottomTrailing
            )
        )

        let renderer = ImageRenderer(content: showcaseView)
        renderer.scale = 2.0
        guard let cgImg = renderer.cgImage else {
            throw NSError(domain: "PreviewRender", code: 1, userInfo: [NSLocalizedDescriptionKey: "Failed to render CGImage"])
        }
        let rep = NSBitmapImageRep(cgImage: cgImg)
        guard let pngData = rep.representation(using: .png, properties: [:]) else {
            throw NSError(domain: "PreviewRender", code: 2, userInfo: [NSLocalizedDescriptionKey: "Failed to encode PNG"])
        }
        let outFile = dirURL.appendingPathComponent("mac_showcase_all_styles.png")
        try pngData.write(to: outFile)
        print("RENDERED_MAC_SHOWCASE: \(outFile.path) (\(cgImg.width)x\(cgImg.height))")
    }

    @ViewBuilder
    private static func styleBlock<V: View>(_ title: String, _ content: V) -> some View {
        VStack(alignment: .leading, spacing: 7) {
            Text(title)
                .font(.system(size: 11.5, weight: .semibold, design: .rounded))
                .foregroundColor(Color.white.opacity(0.75))
            content
        }
    }
}

@main
struct QuotaCapsuleEntry {
    static func main() {
        let args = CommandLine.arguments
        if args.contains("--mcp-launcher") {
            let server = McpStdioServer()
            server.runLoop()
            return
        }

        if let idx = args.firstIndex(of: "--render-preview"), idx + 1 < args.count {
            let outDir = args[idx + 1]
            let app = NSApplication.shared
            app.setActivationPolicy(.prohibited)
            Task { @MainActor in
                do {
                    try CloudPreviewRenderer.renderAll(to: outDir)
                    exit(0)
                } catch {
                    fputs("Preview render error: \(error)\n", stderr)
                    exit(1)
                }
            }
            RunLoop.main.run()
            return
        }

        let app = NSApplication.shared
        let delegate = AppController()
        app.delegate = delegate
        app.run()
    }
}
