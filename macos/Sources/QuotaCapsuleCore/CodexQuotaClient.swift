import Darwin
import Foundation

enum CodexQuotaClient {
    private enum QueryError: Error {
        case timeout, signedOut, invalidResponse
    }

    static func fetch(environment: [String: String], timeout: TimeInterval = 10) -> QuotaSnapshot {
        guard let executable = findExecutable(in: environment) else {
            return failure(I18n.t("未找到 Codex CLI 或桌面应用", "Codex CLI or desktop app not found"))
        }

        let process = Process()
        let input = Pipe()
        let output = Pipe()
        process.executableURL = executable
        process.arguments = ["app-server"]
        process.environment = environment
        process.standardInput = input
        process.standardOutput = output
        process.standardError = FileHandle.nullDevice
        let exited = DispatchSemaphore(value: 0)
        process.terminationHandler = { _ in exited.signal() }

        do {
            try process.run()
        } catch {
            return failure(I18n.t("无法启动 Codex CLI", "Failed to start Codex CLI"))
        }
        let writer = input.fileHandleForWriting
        defer {
            try? writer.close()
            if exited.wait(timeout: .now() + 0.3) == .timedOut, process.isRunning {
                process.terminate()
            }
        }

        do {
            // CLI 提前退出时，只让本管道的写入失败，避免 SIGPIPE 结束菜单栏应用。
            _ = fcntl(writer.fileDescriptor, F_SETNOSIGPIPE, 1)
            let deadline = ProcessInfo.processInfo.systemUptime + timeout
            var buffer = Data()
            let reader = output.fileHandleForReading
            let initialize =
                #"{"id":1,"method":"initialize","params":{"clientInfo":{"name":"quota-capsule","version":"\#(AppInfo.version)"}}}"#
            try writer.write(contentsOf: Data((initialize + "\n").utf8))
            _ = try readResult(id: 1, from: reader, buffer: &buffer, deadline: deadline)

            let query = """
                {"method":"initialized","params":{}}
                {"id":2,"method":"account/rateLimits/read","params":{}}
                """
            try writer.write(contentsOf: Data((query + "\n").utf8))
            let result = try readResult(id: 2, from: reader, buffer: &buffer, deadline: deadline)
            var snap = QuotaParsers.parseCodexResult(result)
            let home = environment["HOME"] ?? FileManager.default.homeDirectoryForCurrentUser.path
            let authPath = "\(home)/.codex/auth.json"
            if let rawAuth = try? String(contentsOfFile: authPath, encoding: .utf8) {
                let sub = QuotaParsers.parseCodexAuthSubscription(rawAuthJSON: rawAuth)
                if let until = sub.expiresAtIso { snap.subscriptionExpiresAtIso = until }
                if let plan = sub.plan { snap.subscriptionPlan = plan }
            }
            return snap
        } catch QueryError.timeout {
            return failure(I18n.t("Codex 额度同步超时", "Codex quota sync timed out"))
        } catch QueryError.signedOut {
            return failure(I18n.t("请用 ChatGPT 账号登录 Codex", "Sign in to Codex with ChatGPT"))
        } catch {
            return failure(I18n.t("Codex 额度查询失败", "Codex quota request failed"))
        }
    }

    private static func findExecutable(in environment: [String: String]) -> URL? {
        let paths = (environment["PATH"] ?? "").split(separator: ":")
        var candidates = paths.filter { $0.hasPrefix("/") }.map { "\($0)/codex" }
        let home = environment["HOME"] ?? FileManager.default.homeDirectoryForCurrentUser.path
        for directory in ["\(home)/Applications", "/Applications"] {
            for app in ["Codex.app", "ChatGPT.app"] {
                let resources = "\(directory)/\(app)/Contents/Resources"
                candidates.append("\(resources)/codex")
                candidates.append("\(resources)/codex-cli/CodexCLI.app/Contents/MacOS/codex")
                candidates.append("\(resources)/codex-cli/bin/codex")
            }
        }
        let fm = FileManager.default
        for path in candidates where fm.isExecutableFile(atPath: path) {
            var isDirectory: ObjCBool = false
            if fm.fileExists(atPath: path, isDirectory: &isDirectory), !isDirectory.boolValue {
                return URL(fileURLWithPath: path)
            }
        }
        return nil
    }

    // app-server 使用逐行 JSON，同一次读取可能混有通知或不完整的下一行。
    private static func readResult(
        id: Int, from reader: FileHandle, buffer: inout Data,
        deadline: TimeInterval
    ) throws -> [String: Any] {
        var descriptor = pollfd(fd: reader.fileDescriptor, events: Int16(POLLIN), revents: 0)
        while true {
            while let end = buffer.firstIndex(of: 0x0A) {
                let line = buffer[..<end]
                buffer.removeSubrange(...end)
                guard let message = try? JSONSerialization.jsonObject(with: line) as? [String: Any],
                    message["method"] == nil, message["id"] as? Int == id
                else { continue }
                if let error = message["error"] as? [String: Any] {
                    let text = (error["message"] as? String ?? "").lowercased()
                    if text.contains("authentication required") || text.contains("not logged in") {
                        throw QueryError.signedOut
                    }
                    throw QueryError.invalidResponse
                }
                guard let result = message["result"] as? [String: Any] else { throw QueryError.invalidResponse }
                return result
            }
            guard buffer.count < 1_048_576 else { throw QueryError.invalidResponse }
            let remaining = deadline - ProcessInfo.processInfo.systemUptime
            guard remaining > 0 else { throw QueryError.timeout }
            let ready = poll(&descriptor, 1, Int32(ceil(remaining * 1000)))
            if ready == 0 { throw QueryError.timeout }
            if ready < 0 && errno == EINTR { continue }
            guard ready > 0 else { throw QueryError.invalidResponse }
            let chunk = reader.availableData
            guard !chunk.isEmpty else { throw QueryError.invalidResponse }
            buffer.append(chunk)
        }
    }

    private static func failure(_ message: String) -> QuotaSnapshot {
        QuotaSnapshot(client: .codex, ok: false, error: message)
    }
}
