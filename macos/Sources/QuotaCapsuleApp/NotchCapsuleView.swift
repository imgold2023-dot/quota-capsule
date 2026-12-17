import SwiftUI
import QuotaCapsuleCore

public enum QuotaPalette {
    public static func color(for percent: Int) -> Color {
        if percent < 20 { return Color(red: 0.973, green: 0.443, blue: 0.443) } // #F87171 暖珊瑚红
        if percent < 50 { return Color(red: 0.984, green: 0.749, blue: 0.141) } // #FBBF24 琥珀黄
        return Color(red: 0.204, green: 0.827, blue: 0.600)                   // #34D399 翡翠绿
    }

    public static func brandAccent(for poolName: String) -> Color {
        let lower = poolName.lowercased()
        if lower.contains("gemini") { return Color(red: 0.376, green: 0.647, blue: 0.980) } // #60A5FA
        if lower.contains("claude") { return Color(red: 0.957, green: 0.569, blue: 0.369) } // #F4915E
        if lower.contains("copilot") || lower.contains("premium") || lower.contains("chat") || lower.contains("inline") {
            return Color(red: 0.220, green: 0.741, blue: 0.973) // #38BDF8 冰海蓝
        }
        return Color(red: 0.655, green: 0.545, blue: 0.980) // #A78BFA 极光紫
    }

    public static let prismGradient = AngularGradient(
        gradient: Gradient(colors: [
            Color(red: 0.220, green: 0.741, blue: 0.973), // #38BDF8 青蓝
            Color(red: 0.655, green: 0.545, blue: 0.980), // #A78BFA 极光紫
            Color(red: 0.204, green: 0.827, blue: 0.600), // #34D399 翡翠绿
            Color(red: 0.957, green: 0.569, blue: 0.369), // #F4915E 暖橙金
            Color(red: 0.220, green: 0.741, blue: 0.973)
        ]),
        center: .center
    )
}

/// 紧凑态微型环形能量表
public struct MiniRingGauge: View {
    public let percent: Int
    public let accent: Color
    public let size: CGFloat
    public let lineWidth: CGFloat

    public init(percent: Int, accent: Color, size: CGFloat = 18, lineWidth: CGFloat = 2.4) {
        self.percent = percent
        self.accent = accent
        self.size = size
        self.lineWidth = lineWidth
    }

    public var body: some View {
        let health = QuotaPalette.color(for: percent)
        let frac = CGFloat(max(0, min(100, percent))) / 100.0
        ZStack {
            Circle()
                .stroke(Color.white.opacity(0.14), lineWidth: lineWidth)
            Circle()
                .trim(from: 0, to: max(0.02, frac))
                .stroke(health, style: StrokeStyle(lineWidth: lineWidth, lineCap: .round))
                .rotationEffect(.degrees(-90))
                .shadow(color: health.opacity(0.55), radius: 2.5)
            Circle()
                .fill(accent)
                .frame(width: size * 0.28, height: size * 0.28)
        }
        .frame(width: size, height: size)
    }
}

/// 11 颗精密 LED 刻度灯阵（Pro HUD 皮肤专用）
public struct LedScaleBar: View {
    public let percent: Int
    public var segments: Int = 11

    public init(percent: Int, segments: Int = 11) {
        self.percent = percent
        self.segments = segments
    }

    public var body: some View {
        let lit = Int(round(Double(max(0, min(100, percent))) / 100.0 * Double(segments)))
        let health = QuotaPalette.color(for: percent)
        HStack(spacing: 2.2) {
            ForEach(0..<segments, id: \.self) { idx in
                RoundedRectangle(cornerRadius: 1.2)
                    .fill(idx < lit ? health : Color.white.opacity(0.12))
                    .frame(width: 4.5, height: 8.5)
                    .shadow(color: idx < lit ? health.opacity(0.6) : .clear, radius: 1.5)
            }
        }
    }
}

/// Mac 特供紧凑悬浮胶囊（支持 3 套 Mac 专属风格：Dynamic Notch / Apple Glass / Pro HUD）
public struct CompactNotchCapsuleView: View {
    public let style: MacVisualStyle
    public let snapshot: QuotaSnapshot
    public let countdownText: String?
    public let isChinese: Bool

    public init(style: MacVisualStyle, snapshot: QuotaSnapshot, countdownText: String? = nil, isChinese: Bool = I18n.isChinese) {
        self.style = style
        self.snapshot = snapshot
        self.countdownText = countdownText
        self.isChinese = isChinese
    }

    public var body: some View {
        switch style {
        case .dynamicNotch:
            dynamicNotchBody
        case .appleGlass:
            appleGlassBody
        case .proHud:
            proHudBody
        }
    }

    /// 风格 1：Mac 特供主打「灵动极光岛 (Dynamic Notch)」
    private var dynamicNotchBody: some View {
        HStack(spacing: 12) {
            ForEach(Array(snapshot.pools.prefix(2).enumerated()), id: \.offset) { idx, pool in
                if idx > 0 {
                    Rectangle()
                        .fill(Color.white.opacity(0.14))
                        .frame(width: 1, height: 16)
                }
                HStack(spacing: 6) {
                    MiniRingGauge(percent: pool.remainingPercent, accent: QuotaPalette.brandAccent(for: pool.name), size: 17, lineWidth: 2.3)
                    VStack(alignment: .leading, spacing: 2.5) {
                        HStack(spacing: 4) {
                            Text(pool.name)
                                .font(.system(size: 10.5, weight: .medium, design: .rounded))
                                .foregroundColor(Color.white.opacity(0.72))
                                .lineLimit(1)
                                .fixedSize(horizontal: true, vertical: false)
                            Text("\(pool.remainingPercent)%")
                                .font(.system(size: 11.5, weight: .bold, design: .rounded).monospacedDigit())
                                .foregroundColor(.white)
                                .lineLimit(1)
                                .fixedSize(horizontal: true, vertical: false)
                        }
                        GeometryReader { geo in
                            ZStack(alignment: .leading) {
                                Capsule().fill(Color.white.opacity(0.12))
                                Capsule()
                                    .fill(
                                        LinearGradient(
                                            colors: [QuotaPalette.brandAccent(for: pool.name), QuotaPalette.color(for: pool.remainingPercent)],
                                            startPoint: .leading,
                                            endPoint: .trailing
                                        )
                                    )
                                    .frame(width: max(4, geo.size.width * CGFloat(pool.remainingPercent) / 100.0))
                            }
                        }
                        .frame(width: 82, height: 2.8)
                    }
                }
            }

            if let cd = countdownText {
                Text(cd)
                    .font(.system(size: 9.5, weight: .semibold, design: .monospaced))
                    .foregroundColor(Color(red: 0.576, green: 0.773, blue: 0.992))
                    .padding(.horizontal, 7)
                    .padding(.vertical, 3)
                    .background(Capsule().fill(Color.white.opacity(0.08)))
            }
        }
        .padding(.horizontal, 14)
        .padding(.vertical, 8)
        .background(
            ZStack {
                Capsule().fill(Color(red: 0.035, green: 0.043, blue: 0.067).opacity(0.96))
                // 顶部极光内镜面高光
                Capsule()
                    .fill(
                        LinearGradient(
                            colors: [Color.white.opacity(0.14), Color.clear],
                            startPoint: .top,
                            endPoint: .center
                        )
                    )
            }
        )
        .overlay(
            Capsule()
                .strokeBorder(QuotaPalette.prismGradient, lineWidth: 1.25)
                .opacity(0.88)
        )
    }

    /// 风格 2：Apple Liquid Glass（液态霜化毛玻璃）
    private var appleGlassBody: some View {
        HStack(spacing: 12) {
            ForEach(Array(snapshot.pools.prefix(2).enumerated()), id: \.offset) { idx, pool in
                if idx > 0 {
                    Circle()
                        .fill(Color.white.opacity(0.32))
                        .frame(width: 3, height: 3)
                }
                HStack(spacing: 6) {
                    Circle()
                        .fill(QuotaPalette.brandAccent(for: pool.name))
                        .frame(width: 6.5, height: 6.5)
                        .shadow(color: QuotaPalette.brandAccent(for: pool.name).opacity(0.8), radius: 3)
                    Text(pool.name)
                        .font(.system(size: 11, weight: .medium, design: .rounded))
                        .foregroundColor(Color.white.opacity(0.82))
                    Text("\(pool.remainingPercent)%")
                        .font(.system(size: 12, weight: .semibold, design: .rounded).monospacedDigit())
                        .foregroundColor(.white)
                }
            }
        }
        .padding(.horizontal, 15)
        .padding(.vertical, 8.5)
        .background(
            ZStack {
                Capsule()
                    .fill(
                        LinearGradient(
                            colors: [
                                Color.white.opacity(0.22),
                                Color(red: 0.56, green: 0.68, blue: 0.88).opacity(0.14),
                                Color.black.opacity(0.28)
                            ],
                            startPoint: .topLeading,
                            endPoint: .bottomTrailing
                        )
                    )
                Capsule()
                    .fill(
                        LinearGradient(
                            colors: [Color.white.opacity(0.28), Color.clear],
                            startPoint: .top,
                            endPoint: .center
                        )
                    )
            }
        )
        .overlay(
            Capsule()
                .strokeBorder(
                    LinearGradient(
                        colors: [Color.white.opacity(0.62), Color.white.opacity(0.14), Color(red: 0.22, green: 0.74, blue: 0.97).opacity(0.38)],
                        startPoint: .topLeading,
                        endPoint: .bottomTrailing
                    ),
                    lineWidth: 1.0
                )
        )
    }

    /// 风格 3：Studio Display 专业精密仪表（Pro HUD）
    private var proHudBody: some View {
        HStack(spacing: 13) {
            ForEach(Array(snapshot.pools.prefix(2).enumerated()), id: \.offset) { idx, pool in
                if idx > 0 {
                    Rectangle()
                        .fill(Color.white.opacity(0.12))
                        .frame(width: 1, height: 18)
                }
                VStack(alignment: .leading, spacing: 3) {
                    HStack(spacing: 5) {
                        Text(pool.name.uppercased())
                            .font(.system(size: 9.5, weight: .bold, design: .monospaced))
                            .foregroundColor(Color.white.opacity(0.62))
                        Text("\(pool.remainingPercent)%")
                            .font(.system(size: 10.5, weight: .bold, design: .monospaced))
                            .foregroundColor(QuotaPalette.color(for: pool.remainingPercent))
                    }
                    LedScaleBar(percent: pool.remainingPercent, segments: 11)
                }
            }
        }
        .padding(.horizontal, 13)
        .padding(.vertical, 7.5)
        .background(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .fill(Color(red: 0.086, green: 0.098, blue: 0.125).opacity(0.96))
        )
        .overlay(
            RoundedRectangle(cornerRadius: 10, style: .continuous)
                .strokeBorder(Color.white.opacity(0.16), lineWidth: 1)
        )
    }
}

/// 展开态全景毛玻璃详情卡（点击 Menu Bar 图标或悬停灵动岛后丝滑滑出）
public struct ExpandedNotchCardView: View {
    public let activeClient: HostClient
    public let activeStyle: MacVisualStyle
    public let snapshot: QuotaSnapshot
    public let burnMinutesByPool: [String: Int]
    public let updateStatusText: String?
    public let isChinese: Bool
    public var onSelectClient: ((HostClient) -> Void)?
    public var onSelectStyle: ((MacVisualStyle) -> Void)?
    public var onToggleLanguage: (() -> Void)?
    public var onRefresh: (() -> Void)?
    public var onToggleFloating: (() -> Void)?
    public var onCheckUpdate: (() -> Void)?
    public var onQuit: (() -> Void)?

    public init(
        activeClient: HostClient,
        activeStyle: MacVisualStyle,
        snapshot: QuotaSnapshot,
        burnMinutesByPool: [String: Int] = [:],
        updateStatusText: String? = nil,
        isChinese: Bool = I18n.isChinese,
        onSelectClient: ((HostClient) -> Void)? = nil,
        onSelectStyle: ((MacVisualStyle) -> Void)? = nil,
        onToggleLanguage: (() -> Void)? = nil,
        onRefresh: (() -> Void)? = nil,
        onToggleFloating: (( ) -> Void)? = nil,
        onCheckUpdate: (() -> Void)? = nil,
        onQuit: (() -> Void)? = nil
    ) {
        self.activeClient = activeClient
        self.activeStyle = activeStyle
        self.snapshot = snapshot
        self.burnMinutesByPool = burnMinutesByPool
        self.updateStatusText = updateStatusText
        self.isChinese = isChinese
        self.onSelectClient = onSelectClient
        self.onSelectStyle = onSelectStyle
        self.onToggleLanguage = onToggleLanguage
        self.onRefresh = onRefresh
        self.onToggleFloating = onToggleFloating
        self.onCheckUpdate = onCheckUpdate
        self.onQuit = onQuit
    }

    public var body: some View {
        VStack(alignment: .leading, spacing: 11) {
            // 顶部标题行 + 版本徽标
            HStack {
                HStack(spacing: 6) {
                    Circle()
                        .fill(QuotaPalette.color(for: snapshot.lowestRemainingPercent ?? 100))
                        .frame(width: 7, height: 7)
                        .shadow(color: QuotaPalette.color(for: snapshot.lowestRemainingPercent ?? 100).opacity(0.75), radius: 3)
                    Text("Quota Capsule")
                        .font(.system(size: 12.5, weight: .semibold, design: .rounded))
                        .foregroundColor(.white)
                    Text("macOS")
                        .font(.system(size: 9.5, weight: .semibold, design: .rounded))
                        .foregroundColor(Color(red: 0.220, green: 0.741, blue: 0.973))
                        .padding(.horizontal, 6)
                        .padding(.vertical, 1.5)
                        .background(Capsule().fill(Color(red: 0.220, green: 0.741, blue: 0.973).opacity(0.16)))
                }
                Spacer()
                HStack(spacing: 6) {
                    Button(action: { onToggleLanguage?() }) {
                        Text(isChinese ? "EN" : "中文")
                            .font(.system(size: 9.5, weight: .semibold, design: .rounded))
                            .foregroundColor(Color.white.opacity(0.76))
                            .padding(.horizontal, 6)
                            .padding(.vertical, 2)
                            .background(Capsule().fill(Color.white.opacity(0.10)))
                    }
                    .buttonStyle(.plain)
                    Text("v\(AppInfo.version)")
                        .font(.system(size: 10, weight: .medium, design: .monospaced))
                        .foregroundColor(Color.white.opacity(0.48))
                }
            }

            // 4 大客户端切换药丸栏
            HStack(spacing: 5) {
                ForEach(HostClient.allCases, id: \.self) { client in
                    let selected = client == activeClient
                    Button(action: { onSelectClient?(client) }) {
                        Text(client.displayName)
                            .font(.system(size: 10.5, weight: selected ? .semibold : .medium, design: .rounded))
                            .foregroundColor(selected ? .white : Color.white.opacity(0.62))
                            .padding(.horizontal, 8)
                            .padding(.vertical, 4)
                            .background(
                                Capsule().fill(selected ? Color.white.opacity(0.16) : Color.white.opacity(0.05))
                            )
                            .overlay(
                                Capsule().strokeBorder(selected ? Color(red: 0.376, green: 0.647, blue: 0.980).opacity(0.65) : Color.clear, lineWidth: 0.9)
                            )
                    }
                    .buttonStyle(.plain)
                }
            }

            // 模型额度池明细列表
            VStack(spacing: 8) {
                if snapshot.ok && !snapshot.pools.isEmpty {
                    ForEach(snapshot.pools) { pool in
                        poolRow(pool)
                    }
                } else {
                    HStack(spacing: 8) {
                        Image(systemName: "exclamationmark.triangle.fill")
                            .foregroundColor(Color(red: 0.984, green: 0.749, blue: 0.141))
                            .font(.system(size: 12))
                        Text(snapshot.error ?? (isChinese ? "暂未检测到该客户端额度数据" : "No live quota data for this client"))
                            .font(.system(size: 11))
                            .foregroundColor(Color.white.opacity(0.72))
                        Spacer()
                    }
                    .padding(10)
                    .background(RoundedRectangle(cornerRadius: 9).fill(Color.white.opacity(0.05)))
                }
            }

            Divider().background(Color.white.opacity(0.12))

            // 3 套 Mac 特供风格快速切换
            HStack(spacing: 6) {
                ForEach(MacVisualStyle.allCases, id: \.self) { st in
                    let isCur = st == activeStyle
                    Button(action: { onSelectStyle?(st) }) {
                        Text(st.localizedTitle(isChinese: isChinese))
                            .font(.system(size: 10.5, weight: isCur ? .semibold : .regular, design: .rounded))
                            .lineLimit(1)
                            .fixedSize(horizontal: true, vertical: false)
                            .foregroundColor(isCur ? .white : Color.white.opacity(0.62))
                            .frame(maxWidth: .infinity)
                            .padding(.horizontal, 8)
                            .padding(.vertical, 5)
                            .background(
                                RoundedRectangle(cornerRadius: 7, style: .continuous)
                                    .fill(isCur ? Color(red: 0.220, green: 0.741, blue: 0.973).opacity(0.24) : Color.white.opacity(0.05))
                            )
                            .overlay(
                                RoundedRectangle(cornerRadius: 7, style: .continuous)
                                    .strokeBorder(isCur ? Color(red: 0.220, green: 0.741, blue: 0.973).opacity(0.65) : Color.clear, lineWidth: 0.8)
                            )
                    }
                    .buttonStyle(.plain)
                }
            }

            // 底部快捷操作条
            HStack {
                Button(action: { onRefresh?() }) {
                    Label(isChinese ? "刷新" : "Refresh", systemImage: "arrow.clockwise")
                        .font(.system(size: 10.5, weight: .medium))
                        .foregroundColor(Color.white.opacity(0.75))
                }
                .buttonStyle(.plain)

                Spacer()

                Button(action: { onToggleFloating?() }) {
                    Label(isChinese ? "显隐灵动岛" : "Notch", systemImage: "macwindow.on.rectangle")
                        .font(.system(size: 10.5, weight: .medium))
                        .foregroundColor(Color.white.opacity(0.75))
                }
                .buttonStyle(.plain)

                Spacer()

                Button(action: { onCheckUpdate?() }) {
                    Label(updateStatusText ?? (isChinese ? "更新" : "Update"), systemImage: "arrow.down.circle")
                        .font(.system(size: 10.5, weight: .medium))
                        .lineLimit(1)
                        .foregroundColor(updateStatusText != nil ? Color(red: 0.220, green: 0.741, blue: 0.973) : Color.white.opacity(0.75))
                }
                .buttonStyle(.plain)

                Spacer()

                Button(action: { onQuit?() }) {
                    Text(isChinese ? "退出" : "Quit")
                        .font(.system(size: 10.5, weight: .medium))
                        .foregroundColor(Color(red: 0.973, green: 0.443, blue: 0.443).opacity(0.9))
                }
                .buttonStyle(.plain)
            }
            .padding(.top, 2)
        }
        .padding(14)
        .frame(width: 336)
        .background(
            ZStack {
                RoundedRectangle(cornerRadius: 16, style: .continuous)
                    .fill(Color(red: 0.055, green: 0.067, blue: 0.098).opacity(0.95))
                RoundedRectangle(cornerRadius: 16, style: .continuous)
                    .fill(
                        LinearGradient(
                            colors: [Color.white.opacity(0.09), Color.clear],
                            startPoint: .topLeading,
                            endPoint: .center
                        )
                    )
            }
        )
        .overlay(
            RoundedRectangle(cornerRadius: 16, style: .continuous)
                .strokeBorder(QuotaPalette.prismGradient, lineWidth: 1.1)
                .opacity(0.72)
        )
        .shadow(color: Color.black.opacity(0.50), radius: 18, x: 0, y: 8)
    }

    private func poolRow(_ pool: QuotaPool) -> some View {
        let health = QuotaPalette.color(for: pool.remainingPercent)
        let brand = QuotaPalette.brandAccent(for: pool.name)
        let countdown = ResetTimeFormatter.formatCountdown(iso: pool.resetAtIso, isChinese: isChinese)
        let burnMin = burnMinutesByPool[pool.id]

        return VStack(alignment: .leading, spacing: 6) {
            HStack {
                HStack(spacing: 6) {
                    Circle()
                        .fill(brand)
                        .frame(width: 7, height: 7)
                    Text(pool.name)
                        .font(.system(size: 12, weight: .semibold, design: .rounded))
                        .foregroundColor(.white)
                    if let note = pool.secondaryNote, !note.isEmpty {
                        Text(note)
                            .font(.system(size: 9.5, weight: .medium))
                            .foregroundColor(Color.white.opacity(0.55))
                    }
                }
                Spacer()
                Text("\(pool.remainingPercent)%")
                    .font(.system(size: 13, weight: .bold, design: .rounded).monospacedDigit())
                    .foregroundColor(health)
            }

            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(Color.white.opacity(0.10))
                    Capsule()
                        .fill(
                            LinearGradient(colors: [brand, health], startPoint: .leading, endPoint: .trailing)
                        )
                        .frame(width: max(6, geo.size.width * CGFloat(pool.remainingPercent) / 100.0))
                        .shadow(color: health.opacity(0.45), radius: 4)
                }
            }
            .frame(height: 5.5)

            HStack {
                if let cd = countdown {
                    Text(cd)
                        .font(.system(size: 10, weight: .medium))
                        .foregroundColor(Color.white.opacity(0.56))
                }
                Spacer()
                if let bm = burnMin {
                    Text(isChinese ? "⚡ 预计 \(bm)m 耗尽" : "⚡ ~\(bm)m left at pace")
                        .font(.system(size: 10, weight: .semibold))
                        .foregroundColor(Color(red: 0.984, green: 0.749, blue: 0.141))
                }
            }
        }
        .padding(.horizontal, 11)
        .padding(.vertical, 9)
        .background(
            RoundedRectangle(cornerRadius: 11, style: .continuous)
                .fill(Color.white.opacity(0.055))
        )
    }
}
