import CoreGraphics
// Copyright (c) 2026 imgold2023-dot
// SPDX-License-Identifier: MIT

import Foundation

public enum AppInfo {
    public static let version = "3.2.2"
    public static let githubRepoUrl = "https://github.com/imgold2023-dot/quota-capsule"
}

public enum HostClient: String, CaseIterable, Codable {
    case antigravity
    case codex
    case copilot
    case claudecode

    public var displayName: String {
        switch self {
        case .antigravity: return "Antigravity"
        case .codex: return "Codex"
        case .copilot: return "VS Code"
        case .claudecode: return "Claude Code"
        }
    }
}

public enum MacVisualStyle: String, CaseIterable, Codable {
    case dynamicNotch = "notch"
    case appleGlass = "glass"
    case proHud = "pro"

    public func localizedTitle(isChinese: Bool) -> String {
        switch self {
        case .dynamicNotch: return isChinese ? "灵动极光岛" : "Dynamic Notch"
        case .appleGlass: return isChinese ? "液态毛玻璃" : "Apple Glass"
        case .proHud: return isChinese ? "专业仪表" : "Pro HUD"
        }
    }

    public var next: MacVisualStyle {
        switch self {
        case .dynamicNotch: return .appleGlass
        case .appleGlass: return .proHud
        case .proHud: return .dynamicNotch
        }
    }
}

public enum I18n {
    public static var languageOverride: Bool? = nil

    public static var isChinese: Bool {
        if let ov = languageOverride { return ov }
        if let env = ProcessInfo.processInfo.environment["QUOTA_CAPSULE_LANG"]?.lowercased(), !env.isEmpty {
            return env.hasPrefix("zh")
        }
        if let first = Locale.preferredLanguages.first?.lowercased() {
            return first.hasPrefix("zh")
        }
        return false
    }

    public static func applyPreference(_ pref: String?) {
        let lower = (pref ?? "auto").trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        if lower == "zh" {
            languageOverride = true
        } else if lower == "en" {
            languageOverride = false
        } else {
            languageOverride = nil
        }
    }

    public static func t(_ zh: String, _ en: String) -> String {
        return isChinese ? zh : en
    }
}

public struct QuotaPool: Codable, Equatable, Identifiable {
    public var id: String
    public var name: String
    public var remainingPercent: Int
    public var status: String
    public var secondaryNote: String?
    public var resetAtIso: String?

    public init(
        id: String,
        name: String,
        remainingPercent: Int,
        status: String = "ok",
        secondaryNote: String? = nil,
        resetAtIso: String? = nil
    ) {
        self.id = id
        self.name = name
        self.remainingPercent = max(0, min(100, remainingPercent))
        self.status = status
        self.secondaryNote = secondaryNote
        self.resetAtIso = resetAtIso
    }

    public static func statusFor(percent: Int) -> String {
        if percent < 20 { return "critical" }
        if percent < 50 { return "warn" }
        return "ok"
    }
}

public struct QuotaSnapshot: Codable, Equatable {
    public var client: HostClient
    public var ok: Bool
    public var error: String?
    public var pools: [QuotaPool]
    public var updatedAt: Date

    public init(
        client: HostClient,
        ok: Bool,
        error: String? = nil,
        pools: [QuotaPool] = [],
        updatedAt: Date = Date()
    ) {
        self.client = client
        self.ok = ok
        self.error = error
        self.pools = pools
        self.updatedAt = updatedAt
    }

    public var lowestRemainingPercent: Int? {
        guard ok, !pools.isEmpty else { return nil }
        return pools.map { $0.remainingPercent }.min()
    }
}

public struct BurnSample {
    public let date: Date
    public let remainingPercent: Int
    public init(date: Date, remainingPercent: Int) {
        self.date = date
        self.remainingPercent = remainingPercent
    }
}

public final class BurnRateTracker {
    private var history: [String: [BurnSample]] = [:]
    private let lock = NSLock()

    public init() {}

    public func record(client: HostClient, snapshot: QuotaSnapshot, now: Date = Date()) {
        guard snapshot.ok else { return }
        let cutoff = now.addingTimeInterval(-30 * 60)
        lock.lock()
        defer { lock.unlock() }
        for pool in snapshot.pools {
            let key = "\(client.rawValue):\(pool.id)"
            var list = history[key] ?? []
            list.removeAll { $0.date < cutoff }
            if let last = list.last, now.timeIntervalSince(last.date) < 20 && last.remainingPercent == pool.remainingPercent {
                history[key] = list
                continue
            }
            list.append(BurnSample(date: now, remainingPercent: pool.remainingPercent))
            history[key] = list
        }
    }

    /// 返回预计耗尽的剩余分钟数（nil 表示暂无明显消耗）
    public func estimatedMinutesToEmpty(client: HostClient, poolId: String, now: Date = Date()) -> Int? {
        lock.lock()
        let key = "\(client.rawValue):\(poolId)"
        let samples = history[key] ?? []
        lock.unlock()

        guard samples.count >= 2, let first = samples.first, let last = samples.last else { return nil }
        let dtMin = last.date.timeIntervalSince(first.date) / 60.0
        guard dtMin >= 1.0 else { return nil }
        let drop = Double(first.remainingPercent - last.remainingPercent)
        guard drop >= 1.0 else { return nil }
        let ratePerMin = drop / dtMin
        guard ratePerMin > 0.01 else { return nil }
        return max(1, Int(round(Double(last.remainingPercent) / ratePerMin)))
    }
}

public struct MacCapsulePrefs: Codable {
    public var visualStyle: MacVisualStyle = .dynamicNotch
    public var showFloatingNotch: Bool = true
    public var floatingNotchCenter: CGPoint?
    public var activeClient: HostClient = .antigravity
    public var hasSeenOnboarding: Bool = false
    public var languagePreference: String? = "auto"

    public init() {}

    public static var prefsURL: URL {
        let home = FileManager.default.homeDirectoryForCurrentUser
        return home
            .appendingPathComponent(".gemini/antigravity/plugin_data/quota-bar", isDirectory: true)
            .appendingPathComponent("macos_capsule_prefs.json")
    }

    public static func load() -> MacCapsulePrefs {
        guard let data = try? Data(contentsOf: prefsURL),
              let decoded = try? JSONDecoder().decode(MacCapsulePrefs.self, from: data) else {
            return MacCapsulePrefs()
        }
        return decoded
    }

    public func save() {
        let url = Self.prefsURL
        try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
        if let data = try? encoder.encode(self) {
            try? data.write(to: url, options: .atomic)
        }
    }
}

public enum FloatingNotchPlacement {
    public static func origin(center: CGPoint?, size: CGSize, in area: CGRect) -> CGPoint {
        let x = (center?.x ?? area.midX) - size.width / 2
        let y = center.map { $0.y - size.height / 2 } ?? (area.maxY - size.height - 8)
        return CGPoint(
            x: max(area.minX, min(x, area.maxX - size.width)),
            y: max(area.minY, min(y, area.maxY - size.height))
        )
    }
}

public enum ResetTimeFormatter {
    public static func formatCountdown(iso: String?, now: Date = Date(), isChinese: Bool = I18n.isChinese) -> String? {
        guard let iso = iso, !iso.isEmpty else { return nil }
        let f1 = ISO8601DateFormatter()
        f1.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        let f2 = ISO8601DateFormatter()
        f2.formatOptions = [.withInternetDateTime]

        guard let target = f1.date(from: iso) ?? f2.date(from: iso) else { return nil }
        let diff = Int(target.timeIntervalSince(now))
        if diff <= 0 { return isChinese ? "即将重置" : "Resetting" }
        let days = diff / 86400
        let hours = (diff % 86400) / 3600
        let mins = (diff % 3600) / 60
        if days > 0 {
            return isChinese ? "\(days)天 \(hours)h 后重置" : "Resets in \(days)d \(hours)h"
        }
        if hours > 0 {
            return isChinese ? "\(hours)h \(mins)m 后重置" : "Resets in \(hours)h \(mins)m"
        }
        return isChinese ? "\(max(1, mins))m 后重置" : "Resets in \(max(1, mins))m"
    }
}
