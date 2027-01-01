import Foundation

public final class McpStdioServer {
    private let service: LiveQuotaService
    private let fetcherOverride: ((HostClient) -> QuotaSnapshot)?

    public init(service: LiveQuotaService = LiveQuotaService(), fetcherOverride: ((HostClient) -> QuotaSnapshot)? = nil) {
        self.service = service
        self.fetcherOverride = fetcherOverride
    }

    public func handleLine(_ rawLine: String) -> String? {
        let trimmed = rawLine.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmed.isEmpty, trimmed.utf8.count <= 65536,
              let data = trimmed.data(using: .utf8),
              let req = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let id = req["id"] else {
            return nil
        }

        let method = (req["method"] as? String) ?? ""
        let result: Any

        switch method {
        case "initialize":
            result = [
                "protocolVersion": "2024-11-05",
                "capabilities": ["tools": [:], "resources": [:]],
                "serverInfo": ["name": "quota-capsule", "version": AppInfo.version]
            ]

        case "tools/list":
            result = [
                "tools": [
                    [
                        "name": "get_quota_status",
                        "description": "Fetch real-time remaining model quotas and reset timestamps for Antigravity 2.0, OpenAI Codex, VS Code (GitHub Copilot), and Claude Code on macOS.",
                        "inputSchema": [
                            "type": "object",
                            "properties": [
                                "client": [
                                    "type": "string",
                                    "enum": ["all", "antigravity", "codex", "copilot", "claudecode"],
                                    "description": "Target client to query (default: all)."
                                ]
                            ]
                        ]
                    ],
                    [
                        "name": "get_capsule_status",
                        "description": "Return macOS Quota Capsule runtime status, version, active visual style (Dynamic Notch / Apple Glass / Pro HUD), and supported clients.",
                        "inputSchema": ["type": "object", "properties": [:]]
                    ],
                    [
                        "name": "capsule_ping",
                        "description": "Verify that Quota Capsule macOS server is reachable.",
                        "inputSchema": ["type": "object", "properties": [:]]
                    ]
                ]
            ]

        case "tools/call":
            let params = req["params"] as? [String: Any]
            let name = (params?["name"] as? String) ?? ""
            let args = params?["arguments"] as? [String: Any]
            let text = handleToolCall(name: name, arguments: args)
            result = ["content": [["type": "text", "text": text]]]

        case "resources/list":
            result = [
                "resources": [
                    [
                        "uri": "quota://live/status",
                        "name": "Live Model Quotas",
                        "description": "Real-time remaining model quotas and reset countdowns for Antigravity 2.0, OpenAI Codex, VS Code (GitHub Copilot), and Claude Code.",
                        "mimeType": "application/json"
                    ]
                ]
            ]

        case "resources/read":
            let jsonText = buildQuotaPayload(clientFilter: "all")
            result = [
                "contents": [
                    [
                        "uri": "quota://live/status",
                        "mimeType": "application/json",
                        "text": jsonText
                    ]
                ]
            ]

        case "prompts/list":
            result = ["prompts": []]

        default:
            result = [:]
        }

        let response: [String: Any] = [
            "jsonrpc": "2.0",
            "id": id,
            "result": result
        ]
        guard let outData = try? JSONSerialization.data(withJSONObject: response, options: [.sortedKeys]),
              let outText = String(data: outData, encoding: .utf8) else {
            return nil
        }
        return outText
    }

    public func runLoop() {
        while let line = readLine() {
            if let resp = handleLine(line) {
                if let data = (resp + "\n").data(using: .utf8) {
                    FileHandle.standardOutput.write(data)
                }
            }
        }
    }

    private func handleToolCall(name: String, arguments: [String: Any]?) -> String {
        switch name {
        case "get_quota_status":
            let target = (arguments?["client"] as? String)?.lowercased() ?? "all"
            return buildQuotaPayload(clientFilter: target)
        case "get_capsule_status":
            let prefs = MacCapsulePrefs.load()
            let payload: [String: Any] = [
                "platform": "macos",
                "version": AppInfo.version,
                "visualStyle": prefs.visualStyle.rawValue,
                "floatingNotch": prefs.showFloatingNotch,
                "menuBarIcon": true,
                "supportedClients": ["antigravity", "codex", "copilot", "claudecode"]
            ]
            return encodeJSON(payload)
        default:
            return "QuotaCapsule macOS is ready (v\(AppInfo.version))."
        }
    }

    private func buildQuotaPayload(clientFilter: String) -> String {
        let targets: [HostClient]
        switch clientFilter {
        case "antigravity": targets = [.antigravity]
        case "codex": targets = [.codex]
        case "copilot", "vscode": targets = [.copilot]
        case "claudecode", "claude": targets = [.claudecode]
        default: targets = HostClient.allCases
        }

        var root: [String: Any] = [
            "platform": "macos",
            "version": AppInfo.version,
            "queriedAt": ISO8601DateFormatter().string(from: Date())
        ]
        let prefs = MacCapsulePrefs.load()
        for client in targets {
            let snap = fetcherOverride?(client) ?? service.fetch(client: client)
            let subInfo = SubscriptionExpiryFormatter.evaluate(client: client, snapshot: snap, prefs: prefs)
            root[client.rawValue] = serializeSnapshot(snap, subscription: subInfo)
        }
        return encodeJSON(root)
    }

    private func serializeSnapshot(_ snap: QuotaSnapshot, subscription: SubscriptionExpiryInfo) -> [String: Any] {
        var obj: [String: Any] = ["ok": snap.ok]
        if let err = snap.error { obj["error"] = err }
        obj["pools"] = snap.pools.map { p -> [String: Any] in
            var d: [String: Any] = [
                "name": p.name,
                "remainingPercent": p.remainingPercent,
                "status": p.status
            ]
            if let note = p.secondaryNote { d["secondaryNote"] = note }
            if let reset = p.resetAtIso { d["resetAt"] = reset }
            return d
        }
        if subscription.hasExpiry {
            var subObj: [String: Any] = [
                "daysRemaining": subscription.daysRemaining,
                "status": subscription.severity,
                "source": subscription.isManual ? "manual" : "auto",
                "monthlyAutoRoll": subscription.monthlyAutoRoll
            ]
            if let plan = subscription.planName, !plan.isEmpty {
                subObj["plan"] = plan
            }
            obj["subscription"] = subObj
        }
        return obj
    }

    private func encodeJSON(_ obj: Any) -> String {
        guard let data = try? JSONSerialization.data(withJSONObject: obj, options: [.sortedKeys]),
              let text = String(data: data, encoding: .utf8) else {
            return "{}"
        }
        return text
    }
}
