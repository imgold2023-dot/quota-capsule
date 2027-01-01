import XCTest
@testable import QuotaCapsuleCore

final class QuotaCapsuleTests: XCTestCase {

    func testAntigravityParserAggregatesLowestPerFamily() {
        let json = """
        {
          "buckets": [
            {"modelId": "gemini-2.5-pro", "remainingFraction": 0.86, "resetTime": "2026-12-15T12:00:00Z"},
            {"modelId": "gemini-2.5-flash", "remainingFraction": 0.64, "resetTime": "2026-12-15T10:00:00Z"},
            {"modelId": "claude-sonnet-4", "remainingFraction": 0.92, "resetTime": "2026-12-16T00:00:00Z"}
          ]
        }
        """
        let snap = QuotaParsers.parseAntigravityJSON(json)
        XCTAssertTrue(snap.ok)
        XCTAssertEqual(snap.pools.count, 2)
        XCTAssertEqual(snap.pools[0].name, "Gemini")
        XCTAssertEqual(snap.pools[0].remainingPercent, 64)
        XCTAssertEqual(snap.pools[1].name, "Claude")
        XCTAssertEqual(snap.pools[1].remainingPercent, 92)
        XCTAssertEqual(snap.lowestRemainingPercent, 64)
    }

    func testAntigravityWeeklyExhaustedOverridesFiveHour100Percent() {
        let json = """
        {
          "command": {
            "name": "usage",
            "data": {
              "groups": [
                {
                  "name": "Gemini Models",
                  "buckets": [
                    {"id": "gemini-weekly", "window": "weekly", "remaining_fraction": 0.0023, "reset_time": "2026-12-17T03:59:04Z"},
                    {"id": "gemini-5h", "window": "5h", "remaining_fraction": 0.9987, "reset_time": "2026-12-15T06:34:06Z"}
                  ]
                },
                {
                  "name": "Claude and GPT models",
                  "buckets": [
                    {"id": "3p-weekly", "window": "weekly", "remaining_fraction": 0.0, "reset_time": "2026-12-21T03:48:27Z"},
                    {"id": "3p-5h", "window": "5h", "disabled": true, "remaining_fraction": 0.242}
                  ]
                }
              ]
            }
          }
        }
        """
        let snap = QuotaParsers.parseAntigravityJSON(json)
        XCTAssertTrue(snap.ok)
        XCTAssertEqual(snap.pools.count, 2)
        // Gemini: weekly=0% must override 5h=100%
        XCTAssertEqual(snap.pools[0].name, "Gemini")
        XCTAssertEqual(snap.pools[0].remainingPercent, 0)
        XCTAssertEqual(snap.pools[0].status, "critical")
        XCTAssertEqual(snap.pools[0].resetAtIso, "2026-12-17T03:59:04Z")
        // Claude: weekly=0% + 5h disabled must show 0%
        XCTAssertEqual(snap.pools[1].name, "Claude")
        XCTAssertEqual(snap.pools[1].remainingPercent, 0)
        XCTAssertEqual(snap.pools[1].status, "critical")
        XCTAssertEqual(snap.pools[1].resetAtIso, "2026-12-21T03:48:27Z")
    }

    func testCodexParserConvertsUsedToRemaining() {
        let json = """
        {
          "rateLimits": {
            "primary": {"usedPercent": 28.5, "resetsAt": 1800000000},
            "secondary": {"usedPercent": 12.0, "resetsAt": 1800500000}
          }
        }
        """
        let snap = QuotaParsers.parseCodexJSON(json)
        XCTAssertTrue(snap.ok)
        XCTAssertEqual(snap.pools.count, 2)
        XCTAssertEqual(snap.pools[0].name, "5h")
        XCTAssertEqual(snap.pools[0].remainingPercent, 72)
        XCTAssertEqual(snap.pools[1].name, "7d")
        XCTAssertEqual(snap.pools[1].remainingPercent, 88)
    }

    func testCodexWeeklyOnlyPlanUsesReportedWindow() {
        let json = """
            {"id":2,"result":{"rateLimits":{
              "primary":{"usedPercent":26,"windowDurationMins":10080,"resetsAt":1800000000},
              "secondary":null
            }}}
            """
        let snap = QuotaParsers.parseCodexJSON(json)
        XCTAssertEqual(snap.pools.map(\.name), ["7d"])
        XCTAssertEqual(snap.lowestRemainingPercent, 74)
        XCTAssertEqual(snap.pools.first?.resetAtIso, "2027-01-15T08:00:00Z")
    }

    func testCodexSelectsCodexBucketFromKeyedLimits() {
        let json = """
            {"result":{"rateLimitsByLimitId":{
              "other":{"primary":{"usedPercent":97}},
              "codex":{"primary":{"usedPercent":15,"windowDurationMins":300},
                       "secondary":{"usedPercent":80,"windowDurationMins":10080}}
            }}}
            """
        let snap = QuotaParsers.parseCodexJSON(json)
        XCTAssertEqual(snap.pools.map(\.name), ["5h", "7d"])
        XCTAssertEqual(snap.pools.map(\.remainingPercent), [85, 20])
    }

    func testCodexMissingUsageDoesNotShowFullQuota() {
        let snap = QuotaParsers.parseCodexJSON(#"{"primary":{},"secondary":{"usedPercent":null}}"#)
        XCTAssertFalse(snap.ok)
        XCTAssertTrue(snap.pools.isEmpty)
    }

    func testCodexBundledCLIHandshakeAndResponseFiltering() throws {
        let snap = try queryCodexFixture(
            bundled: true,
            script: #"""
                [ "$1" = app-server ] || exit 1
                IFS= read -r init
                case "$init" in *'"initialize"'*) ;; *) exit 2 ;; esac
                echo '{"id":1,"result":{}}'
                echo '{"method":"configWarning","params":{}}'
                IFS= read -r ack
                case "$ack" in *'"initialized"'*) ;; *) exit 3 ;; esac
                IFS= read -r query
                case "$query" in *'account/rateLimits/read'*) ;; *) exit 4 ;; esac
                echo '{"id":20,"result":{"rateLimits":{"primary":{"usedPercent":99}}}}'
                echo '{"id":2,"result":{"rateLimits":{"primary":{"usedPercent":8,"windowDurationMins":10080}}}}'
                IFS= read -r eof || exit 0
                """#)
        XCTAssertEqual(snap.lowestRemainingPercent, 92, snap.error ?? "")
        XCTAssertEqual(snap.pools.first?.name, "7d")
    }

    func testCodexAuthenticationErrorDoesNotLeakServerMessage() throws {
        let snap = try queryCodexFixture(
            script: #"""
                read -r init
                echo '{"id":1,"result":{}}'
                read -r ack
                read -r query
                echo '{"id":2,"error":{"code":-32600,"message":"codex account authentication required to read rate limits (private detail)"}}'
                """#)
        XCTAssertFalse(snap.ok)
        XCTAssertEqual(snap.error, I18n.t("请用 ChatGPT 账号登录 Codex", "Sign in to Codex with ChatGPT"))
    }

    func testCodexTimesOutOnIncompleteResponse() throws {
        let snap = try queryCodexFixture(
            timeout: 0.2,
            script: #"""
                read -r init
                printf '%s' '{"id":1'
                read -r next
                """#)
        XCTAssertFalse(snap.ok)
        XCTAssertEqual(snap.error, I18n.t("Codex 额度同步超时", "Codex quota sync timed out"))
    }

    func testCodexHandlesClosedInputAfterInitialization() throws {
        let snap = try queryCodexFixture(
            script: #"""
                read -r init
                exec 0<&-
                echo '{"id":1,"result":{}}'
                """#)
        XCTAssertFalse(snap.ok)
        XCTAssertTrue(snap.pools.isEmpty)
    }

    private func queryCodexFixture(bundled: Bool = false, timeout: TimeInterval = 3, script: String) throws -> QuotaSnapshot {
        let fm = FileManager.default
        let home = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        let path = bundled ? "Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex" : "codex"
        let cli = home.appendingPathComponent(path)
        try fm.createDirectory(at: cli.deletingLastPathComponent(), withIntermediateDirectories: true)
        defer { try? fm.removeItem(at: home) }
        if bundled {
            // PATH 中同名目录有执行权限，也应继续查找应用内的 CLI。
            try fm.createDirectory(at: home.appendingPathComponent("codex"), withIntermediateDirectories: false)
        }
        try ("#!/bin/sh\nset -eu\n" + script + "\n").write(to: cli, atomically: true, encoding: .utf8)
        try fm.setAttributes([.posixPermissions: 0o700], ofItemAtPath: cli.path)
        return CodexQuotaClient.fetch(environment: ["HOME": home.path, "PATH": home.path], timeout: timeout)
    }

    func testCopilotParserSupportsProAndFreeSKU() {
        let proJson = """
        {
          "quota_reset_date_utc": "2027-01-01T00:00:00Z",
          "quota_snapshots": {
            "premium_interactions": {"entitlement": 300, "percent_remaining": 64.2, "unlimited": false},
            "chat": {"entitlement": 0, "unlimited": true}
          }
        }
        """
        let proSnap = QuotaParsers.parseCopilotJSON(proJson)
        XCTAssertTrue(proSnap.ok)
        XCTAssertEqual(proSnap.pools.count, 2)
        XCTAssertEqual(proSnap.pools[0].remainingPercent, 64)
        XCTAssertEqual(proSnap.pools[1].secondaryNote, "Unlimited")

        let freeJson = """
        {
          "quota_reset_date": "2027-01-01",
          "quota_snapshots": {
            "premium_interactions": {"entitlement": 0, "percent_remaining": 0.0, "unlimited": false}
          },
          "limited_user_quotas": {"chat": 45, "completions": 1700},
          "monthly_quotas": {"chat": 50, "completions": 2000}
        }
        """
        let freeSnap = QuotaParsers.parseCopilotJSON(freeJson)
        XCTAssertTrue(freeSnap.ok)
        XCTAssertEqual(freeSnap.pools.count, 2)
        XCTAssertEqual(freeSnap.pools[0].name, "Chat")
        XCTAssertEqual(freeSnap.pools[0].remainingPercent, 90)
        XCTAssertEqual(freeSnap.pools[1].name, "Inline")
        XCTAssertEqual(freeSnap.pools[1].remainingPercent, 85)
    }

    func testClaudeCodeParserAndCriticalThreshold() {
        let json = """
        {
          "five_hour": {"utilization": 88.0, "resets_at": "2026-12-14T20:00:00Z"},
          "seven_day": {"utilization": 30.0, "resets_at": "2026-12-20T00:00:00Z"}
        }
        """
        let snap = QuotaParsers.parseClaudeCodeJSON(json)
        XCTAssertTrue(snap.ok)
        XCTAssertEqual(snap.pools[0].remainingPercent, 12)
        XCTAssertEqual(snap.pools[0].status, "critical")
        XCTAssertEqual(snap.pools[1].remainingPercent, 70)
        XCTAssertEqual(snap.pools[1].status, "ok")
    }

    func testBurnRateTrackerEstimatesDepletion() {
        let tracker = BurnRateTracker()
        let t0 = Date(timeIntervalSince1970: 1_700_000_000)
        let t1 = t0.addingTimeInterval(10 * 60) // 10 分钟掉 20% -> 每分钟 2% -> 剩 60% 预计 30 分钟耗尽
        tracker.record(client: .antigravity, snapshot: QuotaSnapshot(client: .antigravity, ok: true, pools: [QuotaPool(id: "gemini", name: "Gemini", remainingPercent: 80)]), now: t0)
        tracker.record(client: .antigravity, snapshot: QuotaSnapshot(client: .antigravity, ok: true, pools: [QuotaPool(id: "gemini", name: "Gemini", remainingPercent: 60)]), now: t1)
        let mins = tracker.estimatedMinutesToEmpty(client: .antigravity, poolId: "gemini", now: t1)
        XCTAssertEqual(mins, 30)
    }

    func testMacStyleCycle() {
        XCTAssertEqual(MacVisualStyle.dynamicNotch.next, .appleGlass)
        XCTAssertEqual(MacVisualStyle.appleGlass.next, .proHud)
        XCTAssertEqual(MacVisualStyle.proHud.next, .dynamicNotch)
    }

    func testFloatingNotchRestoresSavedCenterAfterSizeChange() throws {
        let json = """
            {"visualStyle":"notch","activeClient":"codex","showFloatingNotch":true,"hasSeenOnboarding":false,
             "floatingNotchCenter":[-500,360]}
            """
        let prefs = try JSONDecoder().decode(MacCapsulePrefs.self, from: Data(json.utf8))
        let encoded = try JSONEncoder().encode(prefs)
        let saved = try JSONDecoder().decode(MacCapsulePrefs.self, from: encoded)
        let area = CGRect(x: -1440, y: 40, width: 1440, height: 820)
        for width in [160.0, 340.0] {
            let size = CGSize(width: width, height: 40)
            let origin = FloatingNotchPlacement.origin(center: saved.floatingNotchCenter, size: size, in: area)
            XCTAssertEqual(origin, CGPoint(x: -500 - width / 2, y: 340))
        }
    }

    func testFloatingNotchSupportsOldPrefsAndClampsToVisibleScreen() throws {
        let json = #"{"visualStyle":"glass","activeClient":"codex","showFloatingNotch":true,"hasSeenOnboarding":false}"#
        let prefs = try JSONDecoder().decode(MacCapsulePrefs.self, from: Data(json.utf8))
        XCTAssertEqual(prefs.activeClient, .codex)
        XCTAssertNil(prefs.floatingNotchCenter)
        let area = CGRect(x: 0, y: 40, width: 1440, height: 820)
        let size = CGSize(width: 180, height: 40)
        let initial = FloatingNotchPlacement.origin(center: nil, size: size, in: area)
        XCTAssertEqual(initial, CGPoint(x: 630, y: 812))
        let edge = FloatingNotchPlacement.origin(center: CGPoint(x: 1436, y: 45), size: size, in: area)
        XCTAssertEqual(edge, CGPoint(x: 1260, y: 40))
    }

    func testMcpStdioServerProtocolAllClients() {
        let server = McpStdioServer(fetcherOverride: { client in
            return QuotaSnapshot(
                client: client,
                ok: true,
                pools: [QuotaPool(id: "main", name: client.displayName, remainingPercent: 88, status: "ok")]
            )
        })

        let initResp = server.handleLine(#"{"jsonrpc":"2.0","id":1,"method":"initialize","params":{}}"#)
        XCTAssertNotNil(initResp)
        XCTAssertTrue(initResp!.contains("quota-capsule"))

        let toolsResp = server.handleLine(#"{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}"#)
        XCTAssertNotNil(toolsResp)
        XCTAssertTrue(toolsResp!.contains("claudecode"))
        XCTAssertTrue(toolsResp!.contains("copilot"))

        let callResp = server.handleLine(#"{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"get_quota_status","arguments":{"client":"all"}}}"#)
        XCTAssertNotNil(callResp)
        XCTAssertTrue(callResp!.contains("antigravity"))
        XCTAssertTrue(callResp!.contains("codex"))
        XCTAssertTrue(callResp!.contains("copilot"))
        XCTAssertTrue(callResp!.contains("claudecode"))

        let statusResp = server.handleLine(#"{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"get_capsule_status","arguments":{}}}"#)
        XCTAssertNotNil(statusResp)
        XCTAssertTrue(statusResp!.contains("macos"))
    }

    func testMacAutoUpdaterVersionComparisonAndSecurity() {
        XCTAssertTrue(MacAutoUpdater.isNewerVersion(remote: "v3.2.2", current: "3.2.1"))
        XCTAssertTrue(MacAutoUpdater.isNewerVersion(remote: "3.10.0", current: "3.2.9"))
        XCTAssertFalse(MacAutoUpdater.isNewerVersion(remote: "v3.2.1", current: "3.2.1"))
        XCTAssertFalse(MacAutoUpdater.isNewerVersion(remote: "3.1.9", current: "3.2.1"))

        let trusted = URL(string: "https://github.com/imgold2023-dot/quota-capsule/releases/download/v3.2.2/QuotaCapsule-macOS-arm64.zip")!
        let trustedCdn = URL(string: "https://objects.githubusercontent.com/github-production-release-asset-2e65be/abc")!
        let badHttp = URL(string: "http://github.com/imgold2023-dot/quota-capsule/releases/download/v3.2.2/QuotaCapsule-macOS-arm64.zip")!
        let badRepo = URL(string: "https://github.com/evil/fake-repo/releases/download/v9.9.9/QuotaCapsule-macOS-arm64.zip")!
        let badHost = URL(string: "https://evil.com/imgold2023-dot/quota-capsule/releases/download/v9.9.9/QuotaCapsule-macOS-arm64.zip")!

        XCTAssertTrue(MacAutoUpdater.isTrustedDownloadURL(trusted))
        XCTAssertTrue(MacAutoUpdater.isTrustedDownloadURL(trustedCdn))
        XCTAssertFalse(MacAutoUpdater.isTrustedDownloadURL(badHttp))
        XCTAssertFalse(MacAutoUpdater.isTrustedDownloadURL(badRepo))
        XCTAssertFalse(MacAutoUpdater.isTrustedDownloadURL(badHost))
    }

    func testMacAutoUpdaterReleaseParsingAndSha256() {
        let payload = """
        {
          "tag_name": "v3.2.2",
          "assets": [
            {"name": "QuotaCapsule.exe", "browser_download_url": "https://github.com/imgold2023-dot/quota-capsule/releases/download/v3.2.2/QuotaCapsule.exe"},
            {"name": "QuotaCapsule-macOS-arm64.zip", "browser_download_url": "https://github.com/imgold2023-dot/quota-capsule/releases/download/v3.2.2/QuotaCapsule-macOS-arm64.zip"},
            {"name": "QuotaCapsule-macOS-arm64.zip.sha256", "browser_download_url": "https://github.com/imgold2023-dot/quota-capsule/releases/download/v3.2.2/QuotaCapsule-macOS-arm64.zip.sha256"}
          ]
        }
        """.data(using: .utf8)!
        let info = MacAutoUpdater.parseLatestReleaseJSON(payload)
        XCTAssertNotNil(info)
        XCTAssertEqual(info?.version, "3.2.2")

        let sample = Data("quota-capsule-macos-binary".utf8)
        let digest = MacAutoUpdater.sha256Hex(of: sample)
        XCTAssertEqual(digest.count, 64)
        XCTAssertEqual(MacAutoUpdater.parseSha256Text("\(digest)  QuotaCapsule-macOS-arm64.zip\n"), digest)
        XCTAssertNil(MacAutoUpdater.parseSha256Text("not-a-valid-sha256"))
        XCTAssertNotNil(MacAutoUpdater.currentAppBundleURL(executablePath: "/Applications/QuotaCapsule.app"))
        XCTAssertNil(MacAutoUpdater.currentAppBundleURL(executablePath: "/tmp/build/QuotaCapsule"))
    }

    func testI18nLanguagePreferenceSwitching() {
        defer { I18n.applyPreference("auto") }
        I18n.applyPreference("zh")
        XCTAssertTrue(I18n.isChinese)
        XCTAssertEqual(I18n.t("周限", "Wk"), "周限")
        I18n.applyPreference("en")
        XCTAssertFalse(I18n.isChinese)
        XCTAssertEqual(I18n.t("周限", "Wk"), "Wk")
        I18n.applyPreference("auto")
        XCTAssertNil(I18n.languageOverride)
    }

    func testCodexAuthJWTSubscriptionParsing() {
        let claimJson = #"{"https://api.openai.com/auth":{"chatgpt_plan_type":"pro","chatgpt_subscription_active_until":"2027-01-06T13:38:56+00:00"}}"#
        let b64 = Data(claimJson.utf8).base64EncodedString()
            .replacingOccurrences(of: "+", with: "-")
            .replacingOccurrences(of: "/", with: "_")
            .replacingOccurrences(of: "=", with: "")
        let fakeJwt = "eyJhbGciOiJSUzI1NiJ9.\(b64).sig"
        let rawAuth = #"{"tokens":{"id_token":"\#(fakeJwt)"}}"#

        let parsed = QuotaParsers.parseCodexAuthSubscription(rawAuthJSON: rawAuth)
        XCTAssertEqual(parsed.plan, "Pro")
        XCTAssertEqual(parsed.expiresAtIso, "2027-01-06T13:38:56+00:00")
    }

    func testCopilotPaidVsFreeSubscriptionDetection() {
        let paidJson = """
        {
          "access_type_sku": "plus_monthly_subscriber_quota",
          "copilot_plan": "individual",
          "can_upgrade_plan": false,
          "quota_reset_date_utc": "2027-01-15T00:00:00Z",
          "quota_snapshots": {
            "premium_interactions": {"entitlement": 300, "percent_remaining": 80.0, "unlimited": false}
          }
        }
        """
        let paidSnap = QuotaParsers.parseCopilotJSON(paidJson)
        XCTAssertEqual(paidSnap.subscriptionPlan, "Pro")
        XCTAssertEqual(paidSnap.subscriptionExpiresAtIso, "2027-01-15T00:00:00Z")

        let freeJson = """
        {
          "access_type_sku": "free_limited_copilot",
          "copilot_plan": "individual",
          "can_upgrade_plan": true,
          "quota_reset_date_utc": "2027-01-01T00:00:00Z",
          "limited_user_quotas": {"chat": 40, "completions": 1500},
          "monthly_quotas": {"chat": 50, "completions": 2000}
        }
        """
        let freeSnap = QuotaParsers.parseCopilotJSON(freeJson)
        XCTAssertEqual(freeSnap.subscriptionPlan, "Free")
        XCTAssertNil(freeSnap.subscriptionExpiresAtIso)
    }

    func testSubscriptionExpiryRemainingDaysMonthlyRollAndBadgeThreshold() {
        var cal = Calendar(identifier: .gregorian)
        cal.timeZone = TimeZone(secondsFromGMT: 0)!

        let today = SubscriptionExpiryFormatter.parseCalendarDate("2026-03-01", calendar: cal)!
        let jan31 = SubscriptionExpiryFormatter.parseCalendarDate("2026-01-31", calendar: cal)!
        let rolled = SubscriptionExpiryFormatter.rollForwardMonthly(anchorDate: jan31, today: today, calendar: cal)
        XCTAssertEqual(SubscriptionExpiryFormatter.formatCalendarDate(rolled, calendar: cal), "2026-03-31")

        var prefs = MacCapsulePrefs()
        SubscriptionExpiryFormatter.setManualEntry(prefs: &prefs, client: .antigravity, expiryDate: "2026-03-03", monthlyAutoRoll: true)
        let warnInfo = SubscriptionExpiryFormatter.evaluate(client: .antigravity, snapshot: nil, prefs: prefs, now: today, isChinese: true, calendar: cal)
        XCTAssertTrue(warnInfo.hasExpiry)
        XCTAssertEqual(warnInfo.daysRemaining, 2)
        XCTAssertEqual(warnInfo.severity, "warning")
        XCTAssertTrue(warnInfo.showCapsuleBadge)
        XCTAssertEqual(warnInfo.detailText, "剩 2 天到期")
        XCTAssertEqual(warnInfo.badgeText, "剩2天")

        let enNormalSnap = QuotaSnapshot(client: .codex, ok: true, pools: [], subscriptionExpiresAtIso: "2026-03-08T00:00:00Z", subscriptionPlan: "Pro")
        let enInfo = SubscriptionExpiryFormatter.evaluate(client: .codex, snapshot: enNormalSnap, prefs: MacCapsulePrefs(), now: today, isChinese: false, calendar: cal)
        XCTAssertEqual(enInfo.daysRemaining, 7)
        XCTAssertFalse(enInfo.showCapsuleBadge)
        XCTAssertEqual(enInfo.detailText, "Expires in 7d")
    }
}
