import Foundation

public enum QuotaParsers {
    /// 解析 Antigravity (`agy usage --json`) 输出
    public static func parseAntigravityJSON(_ raw: String) -> QuotaSnapshot {
        guard let data = raw.data(using: .utf8),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            return QuotaSnapshot(client: .antigravity, ok: false, error: "Invalid agy JSON")
        }

        var pools: [QuotaPool] = []

        // 优先解析官方 agy usage --json 真实嵌套结构: command.data.groups[*].buckets
        if let command = obj["command"] as? [String: Any],
           let dataObj = command["data"] as? [String: Any],
           let groups = dataObj["groups"] as? [[String: Any]] {
            for group in groups {
                guard let buckets = group["buckets"] as? [[String: Any]], !buckets.isEmpty else { continue }
                let groupName = (group["name"] as? String) ?? "Model"
                let shortName = shortenAntigravityName(groupName)

                var fiveHour: [String: Any]? = nil
                var weekly: [String: Any]? = nil
                for b in buckets {
                    let win = ((b["window"] as? String) ?? "").lowercased()
                    if win == "5h" { fiveHour = b }
                    else if win == "weekly" { weekly = b }
                }

                let fiveHourDisabled = (fiveHour?["disabled"] as? Bool) ?? false
                let fiveHourPct = fiveHour.map { extractPercent(from: $0) } ?? 100
                let weeklyPct = weekly.map { extractPercent(from: $0) } ?? 100

                // 木桶短板原则：周池耗尽、5h 被禁用或周池剩余低于 5h 时，以周池为主提示与主重置倒计时
                let weeklyIsBottleneck = (weekly != nil) && (fiveHour == nil || fiveHourDisabled || weeklyPct <= 0 || weeklyPct < fiveHourPct)

                let primary: [String: Any]
                let primaryPct: Int
                var secondaryNote: String? = nil

                if weeklyIsBottleneck, let w = weekly {
                    primary = w
                    primaryPct = weeklyPct
                    secondaryNote = I18n.t("周限", "Wk")
                } else {
                    primary = fiveHour ?? weekly ?? buckets[0]
                    primaryPct = extractPercent(from: primary)
                    if fiveHour != nil, weekly != nil, weeklyPct < 100 {
                        secondaryNote = "/\(weeklyPct)%"
                    }
                }

                let reset = (primary["reset_time"] as? String) ?? (primary["resetTime"] as? String) ?? (primary["resetsAt"] as? String)
                let id = (primary["id"] as? String) ?? shortName.lowercased()
                pools.append(QuotaPool(
                    id: id,
                    name: shortName,
                    remainingPercent: primaryPct,
                    status: QuotaPool.statusFor(percent: primaryPct),
                    secondaryNote: secondaryNote,
                    resetAtIso: reset
                ))
            }
        }

        if pools.isEmpty, let buckets = obj["buckets"] as? [[String: Any]] {
            for b in buckets {
                let model = (b["modelId"] as? String) ?? (b["name"] as? String) ?? "Model"
                let pct = extractPercent(from: b)
                let reset = (b["resetTime"] as? String) ?? (b["reset_time"] as? String) ?? (b["resetsAt"] as? String)
                let shortName = shortenAntigravityName(model)
                if let idx = pools.firstIndex(where: { $0.name == shortName }) {
                    if pct < pools[idx].remainingPercent {
                        pools[idx].remainingPercent = pct
                        pools[idx].status = QuotaPool.statusFor(percent: pct)
                        if reset != nil { pools[idx].resetAtIso = reset }
                    }
                } else {
                    pools.append(QuotaPool(
                        id: shortName.lowercased(),
                        name: shortName,
                        remainingPercent: pct,
                        status: QuotaPool.statusFor(percent: pct),
                        resetAtIso: reset
                    ))
                }
            }
        } else if let models = obj["models"] as? [[String: Any]] {
            for m in models {
                let name = shortenAntigravityName((m["name"] as? String) ?? (m["id"] as? String) ?? "Model")
                let pct = extractPercent(from: m)
                let reset = (m["resetTime"] as? String) ?? (m["reset_time"] as? String) ?? (m["resetsAt"] as? String)
                pools.append(QuotaPool(
                    id: name.lowercased(),
                    name: name,
                    remainingPercent: pct,
                    status: QuotaPool.statusFor(percent: pct),
                    resetAtIso: reset
                ))
            }
        }

        if pools.isEmpty {
            return QuotaSnapshot(client: .antigravity, ok: false, error: "No quota pools found")
        }
        return QuotaSnapshot(client: .antigravity, ok: true, pools: pools)
    }

    /// 解析 OpenAI Codex rate limits JSON
    public static func parseCodexJSON(_ raw: String) -> QuotaSnapshot {
        guard let data = raw.data(using: .utf8),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            return QuotaSnapshot(client: .codex, ok: false, error: "Invalid Codex JSON")
        }

        return parseCodexResult(obj["result"] as? [String: Any] ?? obj)
    }

    static func parseCodexResult(_ result: [String: Any]) -> QuotaSnapshot {
        let limits = result["rateLimitsByLimitId"] as? [String: Any]
        let root =
            (limits?["codex"] as? [String: Any])
            ?? (result["rateLimits"] as? [String: Any])
            ?? result

        var pools: [QuotaPool] = []
        for (key, fallback) in [("primary", "5h"), ("secondary", "7d")] {
            guard let window = root[key] as? [String: Any],
                let used = window["usedPercent"] as? NSNumber,
                CFGetTypeID(used) != CFBooleanGetTypeID()
            else { continue }
            let remaining = Int(round(max(0, min(100, 100 - used.doubleValue))))
            let name = codexWindowName(window["windowDurationMins"] as? Int, fallback: fallback)
            pools.append(
                QuotaPool(
                    id: pools.contains(where: { $0.id == name }) ? key : name,
                    name: name,
                    remainingPercent: remaining,
                    status: QuotaPool.statusFor(percent: remaining),
                    resetAtIso: epochToIso(window["resetsAt"])
                ))
        }

        if pools.isEmpty {
            return QuotaSnapshot(client: .codex, ok: false, error: I18n.t("未获取到 Codex 额度", "Codex limits unavailable"))
        }
        return QuotaSnapshot(client: .codex, ok: true, pools: pools)
    }

    private static func codexWindowName(_ minutes: Int?, fallback: String) -> String {
        guard let minutes = minutes, minutes > 0 else { return fallback }
        if minutes.isMultiple(of: 1440) { return "\(minutes / 1440)d" }
        if minutes.isMultiple(of: 60) { return "\(minutes / 60)h" }
        return "\(minutes)m"
    }

    /// 解析 GitHub Copilot internal user API JSON（兼容 Pro 与 Free SKU）
    public static func parseCopilotJSON(_ raw: String) -> QuotaSnapshot {
        guard let data = raw.data(using: .utf8),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            return QuotaSnapshot(client: .copilot, ok: false, error: "Invalid Copilot JSON")
        }

        let resetIso = (obj["quota_reset_date_utc"] as? String) ?? (obj["quota_reset_date"] as? String)
        var pools: [QuotaPool] = []

        if let snaps = obj["quota_snapshots"] as? [String: Any] {
            if let prem = snaps["premium_interactions"] as? [String: Any] {
                let unlimited = (prem["unlimited"] as? Bool) ?? false
                let entitlement = (prem["entitlement"] as? Int) ?? 0
                if unlimited {
                    pools.append(QuotaPool(id: "premium", name: "Premium", remainingPercent: 100, status: "ok", secondaryNote: "Unlimited", resetAtIso: resetIso))
                } else if entitlement > 0 {
                    let pct = Int(round((prem["percent_remaining"] as? Double) ?? Double(prem["percent_remaining"] as? Int ?? 0)))
                    pools.append(QuotaPool(id: "premium", name: "Premium", remainingPercent: pct, status: QuotaPool.statusFor(percent: pct), resetAtIso: resetIso))
                }
            }
            if let chat = snaps["chat"] as? [String: Any] {
                let unlimited = (chat["unlimited"] as? Bool) ?? false
                let entitlement = (chat["entitlement"] as? Int) ?? 0
                if unlimited {
                    pools.append(QuotaPool(id: "chat", name: "Chat", remainingPercent: 100, status: "ok", secondaryNote: "Unlimited", resetAtIso: resetIso))
                } else if entitlement > 0 {
                    let pct = Int(round((chat["percent_remaining"] as? Double) ?? Double(chat["percent_remaining"] as? Int ?? 0)))
                    pools.append(QuotaPool(id: "chat", name: "Chat", remainingPercent: pct, status: QuotaPool.statusFor(percent: pct), resetAtIso: resetIso))
                }
            }
            if let comp = snaps["completions"] as? [String: Any], pools.count < 2 {
                let unlimited = (comp["unlimited"] as? Bool) ?? false
                let entitlement = (comp["entitlement"] as? Int) ?? 0
                if unlimited {
                    pools.append(QuotaPool(id: "inline", name: "Inline", remainingPercent: 100, status: "ok", secondaryNote: "Unlimited", resetAtIso: resetIso))
                } else if entitlement > 0 {
                    let pct = Int(round((comp["percent_remaining"] as? Double) ?? Double(comp["percent_remaining"] as? Int ?? 0)))
                    pools.append(QuotaPool(id: "inline", name: "Inline", remainingPercent: pct, status: QuotaPool.statusFor(percent: pct), resetAtIso: resetIso))
                }
            }
        }

        // 兼容 Free SKU limited_user_quotas
        if pools.isEmpty, let limited = obj["limited_user_quotas"] as? [String: Any],
           let monthly = obj["monthly_quotas"] as? [String: Any] {
            if let remChat = limited["chat"] as? Int, let maxChat = monthly["chat"] as? Int, maxChat > 0 {
                let pct = max(0, min(100, Int(round(Double(remChat) * 100.0 / Double(maxChat)))))
                pools.append(QuotaPool(id: "chat", name: "Chat", remainingPercent: pct, status: QuotaPool.statusFor(percent: pct), resetAtIso: resetIso))
            }
            if let remComp = limited["completions"] as? Int, let maxComp = monthly["completions"] as? Int, maxComp > 0 {
                let pct = max(0, min(100, Int(round(Double(remComp) * 100.0 / Double(maxComp)))))
                pools.append(QuotaPool(id: "inline", name: "Inline", remainingPercent: pct, status: QuotaPool.statusFor(percent: pct), resetAtIso: resetIso))
            }
        }

        if pools.isEmpty {
            return QuotaSnapshot(client: .copilot, ok: false, error: "Copilot quota unavailable")
        }

        let sku = (obj["access_type_sku"] as? String) ?? ""
        let copPlan = (obj["copilot_plan"] as? String) ?? ""
        let isFreeSku = sku.lowercased().contains("free")
        let hasExplicitNoUpgrade = (obj["can_upgrade_plan"] as? Bool) == false
        let hasPaidPrem = !pools.isEmpty && pools[0].id == "premium"
        let isPaidCopilot = !isFreeSku && (
            sku.lowercased().contains("subscriber") ||
            sku.lowercased().contains("business") ||
            sku.lowercased().contains("enterprise") ||
            copPlan.lowercased() == "business" ||
            copPlan.lowercased() == "enterprise" ||
            hasExplicitNoUpgrade ||
            (sku.isEmpty && hasPaidPrem)
        )
        let planLabel: String? = isFreeSku
            ? "Free"
            : (!copPlan.isEmpty ? normalizePlanLabel(copPlan) : (isPaidCopilot ? "Pro" : nil))

        return QuotaSnapshot(
            client: .copilot,
            ok: true,
            pools: pools,
            subscriptionExpiresAtIso: isPaidCopilot ? resetIso : nil,
            subscriptionPlan: planLabel
        )
    }

    /// 从本地 ~/.codex/auth.json 的 JWT id_token / access_token 离线解析订阅到期日与套餐等级
    public static func parseCodexAuthSubscription(rawAuthJSON: String) -> (expiresAtIso: String?, plan: String?) {
        guard let data = rawAuthJSON.data(using: .utf8),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            return (nil, nil)
        }
        let tokens = (obj["tokens"] as? [String: Any]) ?? obj
        var foundPlan: String? = nil
        var foundUntil: String? = nil

        for key in ["id_token", "access_token"] {
            guard let jwt = tokens[key] as? String,
                  let payloadData = decodeJWTPayload(jwt),
                  let payload = try? JSONSerialization.jsonObject(with: payloadData) as? [String: Any],
                  let authClaim = payload["https://api.openai.com/auth"] as? [String: Any] else {
                continue
            }
            if foundPlan == nil, let rawPlan = authClaim["chatgpt_plan_type"] as? String, !rawPlan.isEmpty {
                foundPlan = normalizePlanLabel(rawPlan)
            }
            if foundUntil == nil, let rawUntil = authClaim["chatgpt_subscription_active_until"] as? String, !rawUntil.isEmpty {
                foundUntil = rawUntil.trimmingCharacters(in: .whitespacesAndNewlines)
            }
            if foundUntil != nil { break }
        }
        return (foundUntil, foundPlan)
    }

    public static func normalizePlanLabel(_ raw: String?) -> String? {
        guard let trimmed = raw?.trimmingCharacters(in: .whitespacesAndNewlines), !trimmed.isEmpty else { return nil }
        let lower = trimmed.lowercased()
        if lower == "pro" || lower == "individual" { return "Pro" }
        if lower == "plus" { return "Plus" }
        if lower == "team" { return "Team" }
        if lower == "enterprise" { return "Enterprise" }
        if lower == "business" { return "Business" }
        if lower.contains("max") { return "Max" }
        if lower.contains("free") { return "Free" }
        return trimmed.prefix(1).uppercased() + trimmed.dropFirst()
    }

    private static func decodeJWTPayload(_ jwt: String) -> Data? {
        let parts = jwt.trimmingCharacters(in: .whitespacesAndNewlines).split(separator: ".")
        guard parts.count >= 2 else { return nil }
        var b64 = parts[1].replacingOccurrences(of: "-", with: "+").replacingOccurrences(of: "_", with: "/")
        let mod = b64.count % 4
        if mod == 2 { b64 += "==" }
        else if mod == 3 { b64 += "=" }
        else if mod == 1 { return nil }
        return Data(base64Encoded: b64)
    }

    /// 解析 Claude Code OAuth usage JSON
    public static func parseClaudeCodeJSON(_ raw: String) -> QuotaSnapshot {
        guard let data = raw.data(using: .utf8),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            return QuotaSnapshot(client: .claudecode, ok: false, error: "Invalid Claude Code JSON")
        }

        var pools: [QuotaPool] = []
        if let five = obj["five_hour"] as? [String: Any] {
            let used = (five["utilization"] as? Double) ?? Double(five["utilization"] as? Int ?? 0)
            let rem = max(0, min(100, Int(round(100.0 - used))))
            let reset = five["resets_at"] as? String
            pools.append(QuotaPool(id: "5h", name: "5h", remainingPercent: rem, status: QuotaPool.statusFor(percent: rem), resetAtIso: reset))
        }
        if let seven = obj["seven_day"] as? [String: Any] {
            let used = (seven["utilization"] as? Double) ?? Double(seven["utilization"] as? Int ?? 0)
            let rem = max(0, min(100, Int(round(100.0 - used))))
            let reset = seven["resets_at"] as? String
            pools.append(QuotaPool(id: "7d", name: "7d", remainingPercent: rem, status: QuotaPool.statusFor(percent: rem), resetAtIso: reset))
        }

        if pools.isEmpty {
            return QuotaSnapshot(client: .claudecode, ok: false, error: "Claude Code quota unavailable")
        }
        return QuotaSnapshot(client: .claudecode, ok: true, pools: pools)
    }

    private static func extractPercent(from dict: [String: Any]) -> Int {
        if let frac = dict["remaining_fraction"] as? Double {
            return max(0, min(100, Int(round(frac * 100.0))))
        }
        if let frac = dict["remainingFraction"] as? Double {
            return max(0, min(100, Int(round(frac * 100.0))))
        }
        if let pct = dict["remainingPercent"] as? Double {
            return max(0, min(100, Int(round(pct))))
        }
        if let pct = dict["remainingPercent"] as? Int {
            return max(0, min(100, pct))
        }
        if let used = dict["usedPercent"] as? Double {
            return max(0, min(100, Int(round(100.0 - used))))
        }
        return 100
    }

    private static func shortenAntigravityName(_ raw: String) -> String {
        let lower = raw.lowercased()
        if lower.contains("gemini") { return "Gemini" }
        if lower.contains("claude") { return "Claude" }
        if lower.contains("gpt") || lower.contains("o3") || lower.contains("o4") { return "GPT" }
        return raw
    }

    private static func epochToIso(_ val: Any?) -> String? {
        if let s = val as? String, !s.isEmpty { return s }
        if let d = val as? Double, d > 1_000_000_000 {
            let secs = d > 10_000_000_000 ? d / 1000.0 : d
            return ISO8601DateFormatter().string(from: Date(timeIntervalSince1970: secs))
        }
        if let i = val as? Int, i > 1_000_000_000 {
            let secs = i > 10_000_000_000 ? Double(i) / 1000.0 : Double(i)
            return ISO8601DateFormatter().string(from: Date(timeIntervalSince1970: secs))
        }
        return nil
    }
}

public final class LiveQuotaService {
    public init() {}

    public func fetch(client: HostClient) -> QuotaSnapshot {
        switch client {
        case .antigravity: return fetchAntigravity()
        case .codex: return CodexQuotaClient.fetch(environment: cliEnvironment)
        case .copilot: return fetchCopilot()
        case .claudecode: return fetchClaudeCode()
        }
    }

    private func fetchAntigravity() -> QuotaSnapshot {
        guard let output = runCommand(executable: "/usr/bin/env", args: ["AGY_CLI_DISABLE_AUTO_UPDATE=true", "agy", "usage", "--json"], timeout: 6.0) else {
            return QuotaSnapshot(client: .antigravity, ok: false, error: "agy CLI not installed")
        }
        return QuotaParsers.parseAntigravityJSON(output)
    }

    private func fetchCopilot() -> QuotaSnapshot {
        guard let token = runCommand(executable: "/usr/bin/env", args: ["gh", "auth", "token"], timeout: 4.0)?
            .trimmingCharacters(in: .whitespacesAndNewlines), !token.isEmpty else {
            return QuotaSnapshot(client: .copilot, ok: false, error: "GitHub CLI not signed in")
        }
        guard let url = URL(string: "https://api.github.com/copilot_internal/user") else {
            return QuotaSnapshot(client: .copilot, ok: false, error: "Invalid URL")
        }
        var req = URLRequest(url: url, timeoutInterval: 6.0)
        req.setValue("token \(token)", forHTTPHeaderField: "Authorization")
        req.setValue("application/json", forHTTPHeaderField: "Accept")
        req.setValue("QuotaCapsule/\(AppInfo.version)", forHTTPHeaderField: "User-Agent")

        guard let body = syncHTTP(req) else {
            return QuotaSnapshot(client: .copilot, ok: false, error: "Copilot API request failed")
        }
        return QuotaParsers.parseCopilotJSON(body)
    }

    private func fetchClaudeCode() -> QuotaSnapshot {
        let credPath = FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent(".claude/.credentials.json")
        guard let data = try? Data(contentsOf: credPath),
              let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let oauth = obj["claudeAiOauth"] as? [String: Any],
              let token = oauth["accessToken"] as? String, !token.isEmpty else {
            return QuotaSnapshot(client: .claudecode, ok: false, error: "Claude Code not signed in")
        }
        guard let url = URL(string: "https://api.anthropic.com/api/oauth/usage") else {
            return QuotaSnapshot(client: .claudecode, ok: false, error: "Invalid URL")
        }
        var req = URLRequest(url: url, timeoutInterval: 6.0)
        req.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization")
        req.setValue("oauth-2025-04-20", forHTTPHeaderField: "anthropic-beta")
        req.setValue("application/json", forHTTPHeaderField: "Accept")

        guard let body = syncHTTP(req) else {
            return QuotaSnapshot(client: .claudecode, ok: false, error: "Claude usage API failed")
        }
        var snap = QuotaParsers.parseClaudeCodeJSON(body)
        if let rawPlan = oauth["subscriptionType"] as? String {
            snap.subscriptionPlan = QuotaParsers.normalizePlanLabel(rawPlan)
        }
        return snap
    }

    private var cliEnvironment: [String: String] {
        var env = ProcessInfo.processInfo.environment
        let extraPath = "/opt/homebrew/bin:/usr/local/bin:\(FileManager.default.homeDirectoryForCurrentUser.path)/.local/bin"
        env["PATH"] = extraPath + ":" + (env["PATH"] ?? "/usr/bin:/bin")
        return env
    }

    private func runCommand(executable: String, args: [String], timeout: TimeInterval) -> String? {
        let proc = Process()
        proc.executableURL = URL(fileURLWithPath: executable)
        proc.arguments = args
        proc.environment = cliEnvironment

        let pipe = Pipe()
        proc.standardOutput = pipe
        proc.standardError = Pipe()

        do {
            try proc.run()
        } catch {
            return nil
        }

        let sem = DispatchSemaphore(value: 0)
        proc.terminationHandler = { _ in sem.signal() }
        if sem.wait(timeout: .now() + timeout) == .timedOut {
            proc.terminate()
            return nil
        }
        guard proc.terminationStatus == 0 else { return nil }
        let out = pipe.fileHandleForReading.readDataToEndOfFile()
        return String(data: out, encoding: .utf8)
    }

    private func syncHTTP(_ request: URLRequest) -> String? {
        let sem = DispatchSemaphore(value: 0)
        var result: String? = nil
        let task = URLSession.shared.dataTask(with: request) { data, resp, _ in
            if let http = resp as? HTTPURLResponse, (200..<300).contains(http.statusCode),
               let data = data, let text = String(data: data, encoding: .utf8) {
                result = text
            }
            sem.signal()
        }
        task.resume()
        _ = sem.wait(timeout: .now() + 7.0)
        return result
    }
}
