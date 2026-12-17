# 安全政策 / Security Policy

## 安全边界与架构

- 应用不向第三方分析服务上传凭据、源码或使用统计。额度查询依赖本地命令行工具和官方服务，更新来自 GitHub。
- MCP 使用本地标准输入输出，不监听网络端口。只读工具包括 `get_quota_status`、`get_capsule_status` 和 `capsule_ping`，资源为 `quota://live/status`。Windows 端限制单行长度为 64 KB。
- Windows 不写入注册表启动项。更新器使用 TLS 1.2 或更高版本，检查初始和重定向下载地址、文件大小及 PE 文件头。发布校验文件时必须通过 SHA256 校验。重启时拒绝含批处理元字符的路径。
- macOS 安装脚本校验 ZIP 的 SHA256。应用采用临时签名，不能用于验证开发者身份。

## 报告漏洞

请通过 [GitHub 私密报告](https://github.com/imgold2023-dot/quota-capsule/security/advisories/new) 提交，避免在公开 Issue 中披露利用细节。

## Security Boundaries & Architecture

**Quota Capsule** is designed with minimal attack surface and full source transparency:

- **Zero Telemetry & Zero Third-Party Servers**: Quota Capsule never uploads credentials, source code, or usage telemetry to any third-party server. It only communicates with local official CLIs (`agy`, `codex`, `gh`) or official HTTPS endpoints (`api.github.com`, `api.anthropic.com`).
- **No Listening Network Ports**: The built-in MCP server (`QuotaCapsule.exe --mcp-launcher`) operates strictly over local `stdio` JSON-RPC 2.0 pipes and exposes only read-only quota/status tools (`get_quota_status`, `get_capsule_status`, `capsule_ping`) and the `quota://live/status` resource, with bounded line-length protection (64 KB).
- **Zero Registry Autorun**: Quota Capsule never writes to Windows Registry startup keys.
- **Hardened Auto-Updater**:
  - Enforces TLS 1.2+ only.
  - Validates both initial and post-redirect download URLs against a strict GitHub Releases allowlist (`https://github.com/imgold2023-dot/quota-capsule/releases/download/` and official GitHub release asset CDNs).
  - Enforces maximum binary size, Windows PE (`MZ`) header checks, and mandatory **SHA256 integrity verification** whenever `QuotaCapsule.exe.sha256` is published with the release.
  - Rejects batch metacharacters in file paths to prevent command injection during restart.

The macOS installer verifies the ZIP checksum. Ad-hoc signing does not establish developer identity.

## Reporting a Vulnerability

If you discover a security vulnerability, please do **not** open a public issue with exploit details. Instead, report it privately via GitHub Security Advisories on this repository (`https://github.com/imgold2023-dot/quota-capsule/security/advisories/new`). We will acknowledge and respond promptly.
