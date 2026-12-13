# Security Policy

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

## Reporting a Vulnerability

If you discover a security vulnerability, please do **not** open a public issue with exploit details. Instead, report it privately via GitHub Security Advisories on this repository (`https://github.com/imgold2023-dot/quota-capsule/security/advisories/new`). We will acknowledge and respond promptly.
