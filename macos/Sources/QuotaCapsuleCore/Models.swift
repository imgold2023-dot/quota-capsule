import CoreGraphics
// Copyright (c) 2026 imgold2023-dot
// SPDX-License-Identifier: MIT

import Foundation

public enum AppInfo {
    public static let version = "3.3.0"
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
    public var subscriptionExpiresAtIso: String?
    public var subscriptionPlan: String?

    public init(
        client: HostClient,
        ok: Bool,
        error: String? = nil,
        pools: [QuotaPool] = [],
        updatedAt: Date = Date(),
        subscriptionExpiresAtIso: String? = nil,
        subscriptionPlan: String? = nil
    ) {
        self.client = client
        self.ok = ok
        self.error = error
        self.pools = pools
        self.updatedAt = updatedAt
        self.subscriptionExpiresAtIso = subscriptionExpiresAtIso
        self.subscriptionPlan = subscriptionPlan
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

public struct ManualSubscriptionEntry: Codable, Equatable {
    public var client: String
    public var expiryDate: String
    public var monthlyAutoRoll: Bool

    public init(client: String, expiryDate: String, monthlyAutoRoll: Bool = true) {
        self.client = client
        self.expiryDate = expiryDate
        self.monthlyAutoRoll = monthlyAutoRoll
    }
}

public struct SubscriptionExpiryInfo: Equatable {
    public var client: HostClient
    public var hasExpiry: Bool
    public var daysRemaining: Int
    public var targetDateString: String
    public var isManual: Bool
    public var monthlyAutoRoll: Bool
    public var planName: String?
    public var severity: String
    public var showCapsuleBadge: Bool
    public var detailText: String
    public var badgeText: String

    public init(
        client: HostClient,
        hasExpiry: Bool,
        daysRemaining: Int,
        targetDateString: String,
        isManual: Bool,
        monthlyAutoRoll: Bool,
        planName: String? = nil,
        severity: String = "none",
        showCapsuleBadge: Bool = false,
        detailText: String = "",
        badgeText: String = ""
    ) {
        self.client = client
        self.hasExpiry = hasExpiry
        self.daysRemaining = daysRemaining
        self.targetDateString = targetDateString
        self.isManual = isManual
        self.monthlyAutoRoll = monthlyAutoRoll
        self.planName = planName
        self.severity = severity
        self.showCapsuleBadge = showCapsuleBadge
        self.detailText = detailText
        self.badgeText = badgeText
    }
}

public enum SubscriptionExpiryFormatter {
    public static func getManualEntry(prefs: MacCapsulePrefs, client: HostClient) -> ManualSubscriptionEntry? {
        return prefs.manualSubscriptions?.first(where: {
            $0.client.caseInsensitiveCompare(client.rawValue) == .orderedSame &&
            !$0.expiryDate.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        })
    }

    public static func setManualEntry(prefs: inout MacCapsulePrefs, client: HostClient, expiryDate: String, monthlyAutoRoll: Bool) {
        var list = prefs.manualSubscriptions ?? []
        let trimmed = expiryDate.trimmingCharacters(in: .whitespacesAndNewlines)
        if let idx = list.firstIndex(where: { $0.client.caseInsensitiveCompare(client.rawValue) == .orderedSame }) {
            list[idx].expiryDate = trimmed
            list[idx].monthlyAutoRoll = monthlyAutoRoll
        } else {
            list.append(ManualSubscriptionEntry(client: client.rawValue, expiryDate: trimmed, monthlyAutoRoll: monthlyAutoRoll))
        }
        prefs.manualSubscriptions = list
    }

    public static func removeManualEntry(prefs: inout MacCapsulePrefs, client: HostClient) {
        guard var list = prefs.manualSubscriptions else { return }
        list.removeAll { $0.client.caseInsensitiveCompare(client.rawValue) == .orderedSame }
        prefs.manualSubscriptions = list
    }

    public static func parseCalendarDate(_ raw: String, calendar: Calendar = .current) -> Date? {
        let trimmed = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty else { return nil }
        let normalized = trimmed.replacingOccurrences(of: "/", with: "-").replacingOccurrences(of: ".", with: "-")
        let parts = normalized.split(separator: "-")
        guard parts.count == 3,
              let y = Int(parts[0]), let m = Int(parts[1]), let d = Int(parts[2]),
              (2000...2100).contains(y), (1...12).contains(m), (1...31).contains(d) else {
            return nil
        }
        var comps = DateComponents()
        comps.year = y
        comps.month = m
        comps.day = d
        guard let date = calendar.date(from: comps) else { return nil }
        let check = calendar.dateComponents([.year, .month, .day], from: date)
        guard check.year == y && check.month == m && check.day == d else { return nil }
        return calendar.startOfDay(for: date)
    }

    public static func formatCalendarDate(_ date: Date, calendar: Calendar = .current) -> String {
        let c = calendar.dateComponents([.year, .month, .day], from: date)
        return String(format: "%04d-%02d-%02d", c.year ?? 2027, c.month ?? 1, c.day ?? 1)
    }

    public static func rollForwardMonthly(anchorDate: Date, today: Date, calendar: Calendar = .current) -> Date {
        let startAnchor = calendar.startOfDay(for: anchorDate)
        let startToday = calendar.startOfDay(for: today)
        if startAnchor >= startToday { return startAnchor }

        let anchorComps = calendar.dateComponents([.year, .month, .day], from: startAnchor)
        let todayComps = calendar.dateComponents([.year, .month], from: startToday)
        guard let ay = anchorComps.year, let am = anchorComps.month, let ad = anchorComps.day,
              let ty = todayComps.year, let tm = todayComps.month else {
            return startAnchor
        }

        let baseMonths = max(0, (ty - ay) * 12 + (tm - am))
        var firstOfAnchor = DateComponents()
        firstOfAnchor.year = ay
        firstOfAnchor.month = am
        firstOfAnchor.day = 1
        guard let anchorFirstDate = calendar.date(from: firstOfAnchor) else { return startAnchor }

        for step in baseMonths...(baseMonths + 24) {
            if step <= 0 { continue }
            guard let ymDate = calendar.date(byAdding: .month, value: step, to: anchorFirstDate),
                  let dayRange = calendar.range(of: .day, in: .month, for: ymDate) else {
                continue
            }
            let ymComps = calendar.dateComponents([.year, .month], from: ymDate)
            var candComps = DateComponents()
            candComps.year = ymComps.year
            candComps.month = ymComps.month
            candComps.day = min(ad, dayRange.count)
            if let cand = calendar.date(from: candComps) {
                let startCand = calendar.startOfDay(for: cand)
                if startCand >= startToday { return startCand }
            }
        }
        return startAnchor
    }

    public static func formatRemainingDays(_ days: Int, isChinese: Bool = I18n.isChinese) -> String {
        if days > 0 {
            return isChinese ? "剩 \(days) 天到期" : "Expires in \(days)d"
        }
        if days == 0 {
            return isChinese ? "今日到期" : "Expires today"
        }
        return isChinese ? "已过期 \(-days) 天" : "Expired \(-days)d ago"
    }

    public static func formatBadgeText(_ days: Int, isChinese: Bool = I18n.isChinese) -> String {
        if days > 0 {
            return isChinese ? "剩\(days)天" : "\(days)d left"
        }
        if days == 0 {
            return isChinese ? "今日到期" : "Due today"
        }
        return isChinese ? "已到期" : "Expired"
    }

    public static func evaluate(
        client: HostClient,
        snapshot: QuotaSnapshot?,
        prefs: MacCapsulePrefs,
        now: Date = Date(),
        isChinese: Bool = I18n.isChinese,
        calendar: Calendar = .current
    ) -> SubscriptionExpiryInfo {
        let today = calendar.startOfDay(for: now)
        let plan = snapshot?.subscriptionPlan

        if let manual = getManualEntry(prefs: prefs, client: client),
           let parsed = parseCalendarDate(manual.expiryDate, calendar: calendar) {
            let effective = manual.monthlyAutoRoll
                ? rollForwardMonthly(anchorDate: parsed, today: today, calendar: calendar)
                : parsed
            return buildInfo(
                client: client,
                targetDate: effective,
                today: today,
                isManual: true,
                monthlyAutoRoll: manual.monthlyAutoRoll,
                planName: plan,
                isChinese: isChinese,
                calendar: calendar
            )
        }

        if let autoIso = snapshot?.subscriptionExpiresAtIso,
           let autoDate = parseAutoTimestamp(autoIso, calendar: calendar) {
            return buildInfo(
                client: client,
                targetDate: autoDate,
                today: today,
                isManual: false,
                monthlyAutoRoll: false,
                planName: plan,
                isChinese: isChinese,
                calendar: calendar
            )
        }

        return SubscriptionExpiryInfo(
            client: client,
            hasExpiry: false,
            daysRemaining: 0,
            targetDateString: "",
            isManual: false,
            monthlyAutoRoll: false,
            planName: plan,
            severity: "none",
            showCapsuleBadge: false,
            detailText: "",
            badgeText: ""
        )
    }

    private static func buildInfo(
        client: HostClient,
        targetDate: Date,
        today: Date,
        isManual: Bool,
        monthlyAutoRoll: Bool,
        planName: String?,
        isChinese: Bool,
        calendar: Calendar
    ) -> SubscriptionExpiryInfo {
        let days = calendar.dateComponents([.day], from: today, to: targetDate).day ?? 0
        let sev = days <= 0 ? "critical" : (days <= 3 ? "warning" : "normal")
        let showBadge = days <= 3 && days >= -3
        return SubscriptionExpiryInfo(
            client: client,
            hasExpiry: true,
            daysRemaining: days,
            targetDateString: formatCalendarDate(targetDate, calendar: calendar),
            isManual: isManual,
            monthlyAutoRoll: monthlyAutoRoll,
            planName: planName,
            severity: sev,
            showCapsuleBadge: showBadge,
            detailText: formatRemainingDays(days, isChinese: isChinese),
            badgeText: showBadge ? formatBadgeText(days, isChinese: isChinese) : ""
        )
    }

    private static func parseAutoTimestamp(_ raw: String, calendar: Calendar) -> Date? {
        let trimmed = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty else { return nil }
        if trimmed.count <= 10, let d = parseCalendarDate(trimmed, calendar: calendar) {
            return d
        }
        let f1 = ISO8601DateFormatter()
        f1.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        let f2 = ISO8601DateFormatter()
        f2.formatOptions = [.withInternetDateTime]
        if let dt = f1.date(from: trimmed) ?? f2.date(from: trimmed) {
            return calendar.startOfDay(for: dt)
        }
        return nil
    }
}

public struct MacCapsulePrefs: Codable {
    public var visualStyle: MacVisualStyle = .dynamicNotch
    public var showFloatingNotch: Bool = true
    public var floatingNotchCenter: CGPoint?
    public var activeClient: HostClient = .antigravity
    public var hasSeenOnboarding: Bool = false
    public var languagePreference: String? = "auto"
    public var manualSubscriptions: [ManualSubscriptionEntry]? = nil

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
