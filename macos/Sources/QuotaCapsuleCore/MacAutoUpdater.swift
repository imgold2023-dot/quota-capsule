import CryptoKit
import Foundation

public struct MacReleaseInfo: Equatable {
    public let version: String
    public let zipURL: URL
    public let sha256URL: URL

    public init(version: String, zipURL: URL, sha256URL: URL) {
        self.version = version
        self.zipURL = zipURL
        self.sha256URL = sha256URL
    }
}

public enum MacUpdateOutcome: Equatable {
    case upToDate(current: String)
    case updatedAndRestarting(version: String)
    case availableNotAppBundle(version: String)
    case skippedBusy
    case failed(String)
}

/// macOS 后台静默自动更新器（与 Windows 端同级安全策略：HTTPS 官方白名单、20MB 上限、强制 SHA256 校验、原子替换无缝重启）
public final class MacAutoUpdater {
    public static let shared = MacAutoUpdater()

    public static let latestReleaseAPI = URL(string: "https://api.github.com/repos/imgold2023-dot/quota-capsule/releases/latest")!
    public static let expectedAssetName = "QuotaCapsule-macOS-arm64.zip"
    public static let expectedShaAssetName = "QuotaCapsule-macOS-arm64.zip.sha256"
    public static let maxArchiveBytes = 20 * 1024 * 1024 // 20 MB 安全上限

    private static let allowedDownloadHosts: Set<String> = [
        "github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com",
        "github-releases.githubusercontent.com"
    ]

    private let lock = NSLock()
    private var isUpdating = false
    private var lastAttemptedVersion: String = ""
    private var backgroundTimer: DispatchSourceTimer?

    public init() {}

    /// 启动后台静默更新调度：冷启动延迟 90 秒首检，之后每 6 小时检查一次（仅标准 .app 包静默替换）
    public func startBackgroundSchedule(onBeforeExit: @escaping () -> Void) {
        lock.lock()
        backgroundTimer?.cancel()
        let timer = DispatchSource.makeTimerSource(queue: DispatchQueue.global(qos: .utility))
        timer.schedule(deadline: .now() + 90, repeating: 6 * 3600)
        timer.setEventHandler { [weak self] in
            self?.checkAndInstallIfNeeded(silent: true, onBeforeExit: onBeforeExit, completion: nil)
        }
        backgroundTimer = timer
        lock.unlock()
        timer.resume()
    }

    public func stopBackgroundSchedule() {
        lock.lock()
        backgroundTimer?.cancel()
        backgroundTimer = nil
        lock.unlock()
    }

    /// 异步检查并在有新版本时执行静默下载、SHA256 强校验与原子替换
    public func checkAndInstallIfNeeded(
        silent: Bool,
        onBeforeExit: @escaping () -> Void,
        completion: ((MacUpdateOutcome) -> Void)?
    ) {
        lock.lock()
        if isUpdating {
            lock.unlock()
            completion?(.skippedBusy)
            return
        }
        isUpdating = true
        lock.unlock()

        DispatchQueue.global(qos: .utility).async { [weak self] in
            guard let self = self else { return }
            let outcome = self.performCheckAndUpdateSync(silent: silent, onBeforeExit: onBeforeExit)
            self.lock.lock()
            self.isUpdating = false
            self.lock.unlock()
            completion?(outcome)
        }
    }

    // MARK: - 纯逻辑函数（供单元测试直接覆盖）

    public static func normalizeVersion(_ raw: String) -> String {
        let trimmed = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        let stripped = trimmed.hasPrefix("v") || trimmed.hasPrefix("V") ? String(trimmed.dropFirst()) : trimmed
        if let dash = stripped.firstIndex(of: "-") {
            return String(stripped[..<dash])
        }
        return stripped
    }

    /// 语义化版本比较：remote > current 返回 true
    public static func isNewerVersion(remote: String, current: String) -> Bool {
        let rParts = normalizeVersion(remote).split(separator: ".").compactMap { Int($0) }
        let cParts = normalizeVersion(current).split(separator: ".").compactMap { Int($0) }
        guard !rParts.isEmpty, !cParts.isEmpty else { return false }
        let count = max(rParts.count, cParts.count)
        for i in 0..<count {
            let rv = i < rParts.count ? rParts[i] : 0
            let cv = i < cParts.count ? cParts[i] : 0
            if rv != cv { return rv > cv }
        }
        return false
    }

    /// 严格校验下载 URL：必须为 HTTPS 且属于官方 GitHub 仓库 Releases 白名单
    public static func isTrustedDownloadURL(_ url: URL) -> Bool {
        guard url.scheme?.lowercased() == "https",
              let host = url.host?.lowercased(),
              allowedDownloadHosts.contains(host) else {
            return false
        }
        if host == "github.com" {
            return url.path.hasPrefix("/imgold2023-dot/quota-capsule/releases/download/")
        }
        return true
    }

    /// 从 GitHub Releases API JSON 中解析 macOS 安装包与 SHA256 资产
    public static func parseLatestReleaseJSON(_ data: Data) -> MacReleaseInfo? {
        guard let obj = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let tag = obj["tag_name"] as? String,
              let assets = obj["assets"] as? [[String: Any]] else {
            return nil
        }

        var zipURL: URL? = nil
        var shaURL: URL? = nil
        for asset in assets {
            guard let name = asset["name"] as? String,
                  let urlStr = asset["browser_download_url"] as? String,
                  let url = URL(string: urlStr) else { continue }
            if name == expectedAssetName {
                zipURL = url
            } else if name == expectedShaAssetName {
                shaURL = url
            }
        }

        guard let z = zipURL, let s = shaURL,
              isTrustedDownloadURL(z), isTrustedDownloadURL(s) else {
            return nil
        }
        return MacReleaseInfo(version: normalizeVersion(tag), zipURL: z, sha256URL: s)
    }

    /// 从 `.sha256` 文件文本中提取 64 位小写十六进制哈希
    public static func parseSha256Text(_ raw: String) -> String? {
        let token = raw.trimmingCharacters(in: .whitespacesAndNewlines)
            .split(whereSeparator: { $0 == " " || $0 == "\t" || $0 == "\n" || $0 == "\r" })
            .first
            .map(String.init)?
            .lowercased()
        guard let hash = token, hash.count == 64 else { return nil }
        let hexChars = CharacterSet(charactersIn: "0123456789abcdef")
        guard hash.unicodeScalars.allSatisfy({ hexChars.contains($0) }) else { return nil }
        return hash
    }

    /// 计算内存数据 SHA256 十六进制字符串
    public static func sha256Hex(of data: Data) -> String {
        let digest = SHA256.hash(data: data)
        return digest.map { String(format: "%02x", $0) }.joined()
    }

    /// 定位当前运行中的 `.app` 包根目录（若非 `.app` 启动，如 `swift run`，返回 nil）
    public static func currentAppBundleURL(executablePath: String = Bundle.main.bundlePath) -> URL? {
        let url = URL(fileURLWithPath: executablePath)
        if url.pathExtension.lowercased() == "app" {
            return url
        }
        return nil
    }

    // MARK: - 实际下载、校验与原子替换流程

    private func performCheckAndUpdateSync(silent: Bool, onBeforeExit: @escaping () -> Void) -> MacUpdateOutcome {
        guard let apiData = syncDownload(url: Self.latestReleaseAPI, maxBytes: 512 * 1024),
              let release = Self.parseLatestReleaseJSON(apiData) else {
            return .failed(I18n.t("无法获取最新版本信息", "Failed to fetch release info"))
        }

        guard Self.isNewerVersion(remote: release.version, current: AppInfo.version) else {
            return .upToDate(current: AppInfo.version)
        }

        if silent {
            lock.lock()
            let alreadyTried = (lastAttemptedVersion == release.version)
            lastAttemptedVersion = release.version
            lock.unlock()
            if alreadyTried { return .upToDate(current: AppInfo.version) }
        }

        guard let appBundleURL = Self.currentAppBundleURL(),
              FileManager.default.isWritableFile(atPath: appBundleURL.deletingLastPathComponent().path) else {
            return .availableNotAppBundle(version: release.version)
        }

        // 1. 拉取官方 SHA256 校验文件
        guard let shaData = syncDownload(url: release.sha256URL, maxBytes: 4096),
              let shaText = String(data: shaData, encoding: .utf8),
              let expectedSha = Self.parseSha256Text(shaText) else {
            return .failed(I18n.t("无法获取官方 SHA256 校验值", "Failed to fetch official SHA256"))
        }

        // 2. 下载新版 macOS zip（强制白名单重定向与体积上限）
        guard let zipData = syncDownload(url: release.zipURL, maxBytes: Self.maxArchiveBytes) else {
            return .failed(I18n.t("下载更新包失败", "Failed to download update archive"))
        }

        // 3. 强制 SHA256 完整性校验
        let actualSha = Self.sha256Hex(of: zipData)
        guard actualSha == expectedSha else {
            return .failed(I18n.t("SHA256 校验不匹配，已中止更新", "SHA256 verification failed"))
        }

        // 4. 解压到安全临时目录并验证 .app 完整性
        let tmpDir = FileManager.default.temporaryDirectory
            .appendingPathComponent("QuotaCapsuleUpdate-\(UUID().uuidString)", isDirectory: true)
        do {
            try FileManager.default.createDirectory(at: tmpDir, withIntermediateDirectories: true)
            let zipPath = tmpDir.appendingPathComponent(Self.expectedAssetName)
            try zipData.write(to: zipPath, options: .atomic)

            let extractDir = tmpDir.appendingPathComponent("extracted", isDirectory: true)
            try FileManager.default.createDirectory(at: extractDir, withIntermediateDirectories: true)

            let ditto = Process()
            ditto.executableURL = URL(fileURLWithPath: "/usr/bin/ditto")
            ditto.arguments = ["-x", "-k", zipPath.path, extractDir.path]
            try ditto.run()
            ditto.waitUntilExit()
            guard ditto.terminationStatus == 0 else {
                try? FileManager.default.removeItem(at: tmpDir)
                return .failed(I18n.t("解压更新包失败", "Failed to extract update archive"))
            }

            let newAppURL = extractDir.appendingPathComponent("QuotaCapsule.app")
            let newExecURL = newAppURL.appendingPathComponent("Contents/MacOS/QuotaCapsule")
            guard FileManager.default.isExecutableFile(atPath: newExecURL.path) else {
                try? FileManager.default.removeItem(at: tmpDir)
                return .failed(I18n.t("更新包结构异常", "Invalid app bundle in archive"))
            }

            // 5. 启动独立脱离的原子替换脚本（通过位置参数 $1~$4 传参，零 shell 注入风险）
            let script = """
            PID="$1"
            NEW_APP="$2"
            TARGET_APP="$3"
            TMP_ROOT="$4"
            BACKUP_APP="${TARGET_APP}.old"

            for i in $(seq 1 40); do
              kill -0 "$PID" 2>/dev/null || break
              sleep 0.25
            done

            rm -rf "$BACKUP_APP"
            if mv "$TARGET_APP" "$BACKUP_APP" 2>/dev/null; then
              if mv "$NEW_APP" "$TARGET_APP" 2>/dev/null; then
                rm -rf "$BACKUP_APP"
              else
                mv "$BACKUP_APP" "$TARGET_APP" 2>/dev/null || true
                rm -rf "$TMP_ROOT"
                exit 1
              fi
            else
              rm -rf "$TMP_ROOT"
              exit 1
            fi

            xattr -dr com.apple.quarantine "$TARGET_APP" 2>/dev/null || true
            open -n "$TARGET_APP"
            rm -rf "$TMP_ROOT"
            """

            let helper = Process()
            helper.executableURL = URL(fileURLWithPath: "/bin/sh")
            helper.arguments = ["-c", script, "quota-updater", "\(ProcessInfo.processInfo.processIdentifier)", newAppURL.path, appBundleURL.path, tmpDir.path]
            try helper.run()

            DispatchQueue.main.async {
                onBeforeExit()
            }
            return .updatedAndRestarting(version: release.version)
        } catch {
            try? FileManager.default.removeItem(at: tmpDir)
            return .failed(error.localizedDescription)
        }
    }

    private func syncDownload(url: URL, maxBytes: Int) -> Data? {
        guard url.scheme?.lowercased() == "https" else { return nil }
        let delegate = TrustedRedirectDelegate()
        let config = URLSessionConfiguration.ephemeral
        config.timeoutIntervalForRequest = 12
        config.timeoutIntervalForResource = 30
        let session = URLSession(configuration: config, delegate: delegate, delegateQueue: nil)
        defer { session.finishTasksAndInvalidate() }

        var req = URLRequest(url: url, timeoutInterval: 15)
        req.setValue("QuotaCapsule/\(AppInfo.version)", forHTTPHeaderField: "User-Agent")
        req.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")

        let sem = DispatchSemaphore(value: 0)
        var result: Data? = nil
        let task = session.dataTask(with: req) { data, resp, _ in
            if let http = resp as? HTTPURLResponse,
               (200..<300).contains(http.statusCode),
               let data = data, !data.isEmpty, data.count <= maxBytes {
                result = data
            }
            sem.signal()
        }
        task.resume()
        _ = sem.wait(timeout: .now() + 32)
        return result
    }
}

private final class TrustedRedirectDelegate: NSObject, URLSessionTaskDelegate {
    func urlSession(
        _ session: URLSession,
        task: URLSessionTask,
        willPerformHTTPRedirection response: HTTPURLResponse,
        newRequest request: URLRequest,
        completionHandler: @escaping (URLRequest?) -> Void
    ) {
        if let url = request.url, MacAutoUpdater.isTrustedDownloadURL(url) {
            completionHandler(request)
        } else {
            completionHandler(nil)
        }
    }
}
