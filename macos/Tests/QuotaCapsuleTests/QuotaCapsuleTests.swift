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
}
