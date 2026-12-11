# Quota Capsule — Antigravity & Codex 无界融屏实时额度 HUD
[![Indexed on TensorBlock MCP Index](https://mcp-index.tensorblock.co/v1/servers/github-imgold2023-dot-quota-capsule-01e98e53/badge.svg)](https://www.tensorblock.co/mcp/servers/github-imgold2023-dot-quota-capsule-01e98e53)


纯原生单文件 Windows 极简额度指示器（仅约 55 KB，**无需 Node.js、无侧边栏冗余面板、不写 Windows 注册表开机自启**）。采用「无界融屏 · Ghost HUD」设计，平时完全透明无边框直接融进 **Antigravity 2.0** 或 **Codex** 顶栏，一眼看到实时剩余额度。

## 核心特性

- **打开即见、自动隐身、不抢焦点**：
  - 切换到 **Antigravity** 窗口时：自动贴靠顶部，实时显示 Gemini / Claude 模型池 5 小时剩余额度与周剩余比例（如 `Gemini 38% 周84% | Claude 100%`）。
  - 切换到 **Codex** 窗口时：自动贴靠顶部，实时显示 Codex 剩余额度（如 `Codex 7d 25%`，存在 5 小时窗口时一并展示）。
  - 切换到其他软件时自动隐藏；不出现在任务栏与 `Alt+Tab` 中，也不抢走输入焦点。
- **双端官方实时通道**：
  - Antigravity 端通过官方 CLI `agy usage --json` 每 20 秒后台实时同步（直接共享本机 Windows 凭据管理器登录态）。
  - Codex 端通过 Codex 客户端自带的官方 `codex app-server --stdio`（`account/rateLimits/read`）每 15 秒后台实时同步。
- **只随客户端联动启停（零 Node.js、零注册表）**：
  - 打开 Antigravity 或 Codex 自动静默拉起悬浮胶囊；两个客户端全部关闭后自动退出，不留后台残留。
- **双风格自由切换（带平滑过渡动画）**：
  - **无界融屏（Ghost HUD，默认）**：平时完全透明无边框，极简符号 + 等宽百分比 + `1.6px` 极细下划线，鼠标移上浮现微磨砂背板。
  - **精密刻度（Mechanical）**：Teenage Engineering / Braun 工业美学，哑光金属铭牌 + 8 格分段式微型 LED 能量柱 + 等宽工业数字。
  - 支持**左键双击飘窗**或**右键菜单**在两种风格间带微缩放淡入淡出动画丝滑切换，自动记住偏好。
- **无感静默远程更新**：
  - 后台每 6 小时静默检查 GitHub Releases 最新版本；发现新版本后自动在后台完成下载、PE 文件头完整性校验与无缝原地热更新重启，全程零弹窗、零点击打扰。

## 快速使用（Windows 10 / 11）

> **平台与源码透明说明**：本工具为 **Windows 10/11 原生 WPF 桌面悬浮 HUD**（不依赖 Node.js）。完整 C# 源码公开于 `capsule/QuotaCapsule.cs`，可随时通过系统内置 .NET 运行 `.\capsule\build-capsule.ps1` 自行从源码复现编译。

### 方式一：通过 Antigravity 官方插件命令一键安装
```powershell
agy plugin install https://github.com/imgold2023-dot/quota-capsule
```

### 方式二：通过 Codex 官方插件市场命令一键安装
```powershell
codex plugin marketplace add imgold2023-dot/quota-capsule
codex plugin add quota-capsule@quota-capsule
```

### 方式三：双击本地一键安装（同时配好双端自动联动）
下载仓库 ZIP 解压后直接双击根目录的 **`一键安装.bat`**（或在终端运行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1`）：
- 自动检测并按需安装官方 Antigravity CLI（`agy`）；
- 自动配置 Antigravity 与 Codex 联动启停；
- 卸载时直接双击 **`一键卸载.bat`** 即可干净移除。

### 方式四：绿色单文件免安装试用
直接从 [Releases](https://github.com/imgold2023-dot/quota-capsule/releases/latest) 下载 `QuotaCapsule.exe` 双击即可运行（支持后台无感自动更新）。

## 项目结构

```text
quota-bar/
├── 一键安装.bat                # 双击一键安装并配置双端联动
├── 一键卸载.bat                # 双击一键干净卸载
├── install.ps1                # 安装脚本（支持 -SkipAgyInstall / -ForceRebuild）
├── uninstall.ps1              # 卸载脚本（支持 -PurgeData）
├── dist/
│   └── QuotaCapsule.exe       # 45 KB 纯原生单文件悬浮胶囊（内置联动启动器）
├── capsule/
│   ├── QuotaCapsule.cs        # Windows 原生 WPF 源码（Antigravity + Codex 双端）
│   └── build-capsule.ps1      # 使用系统自带 .NET csc.exe 编译单文件 exe
├── plugin.json                # Antigravity 联动描述（无侧边栏面板）
└── mcp_config.json            # Antigravity 零 Node 联动配置
```
