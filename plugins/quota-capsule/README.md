# Quota Capsule · Windows 10 / 11

Windows 悬浮窗显示 AI 剩余额度与重置时间，支持 MCP。 / Windows HUD for AI quotas and reset times with MCP support.

支持 Antigravity、Codex、VS Code 和 Claude Code。双击悬浮窗切换五种样式，悬停查看重置倒计时。请先登录对应客户端。无需 Node.js。

Supports Antigravity, Codex, VS Code and Claude Code. Double-click to cycle through five styles or hover to see reset countdowns. Sign in to the corresponding client first. No Node.js required.

## 安装 / Install

### Codex
```powershell
codex plugin marketplace add imgold2023-dot/quota-capsule
codex plugin add quota-capsule@quota-capsule
```

### Antigravity
```powershell
agy plugin install https://github.com/imgold2023-dot/quota-capsule
```

## 独立运行 / Standalone use

Windows 可直接运行 `dist/QuotaCapsule.exe`，或在仓库根目录双击 `一键安装.bat` 配置联动，使用 `一键卸载.bat` 卸载。Windows 版本会检查 GitHub Releases 并自动更新。

On Windows, run `dist/QuotaCapsule.exe` directly or use `一键安装.bat` in the repository root for client integration. Run `一键卸载.bat` to uninstall. The Windows app checks GitHub Releases for automatic updates.

macOS 请使用独立应用。 / On macOS, use the standalone app.

[中文指南](https://github.com/imgold2023-dot/quota-capsule/blob/main/README.md) · [English guide](https://github.com/imgold2023-dot/quota-capsule/blob/main/README_EN.md) · [下载 / Downloads](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
