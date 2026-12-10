# Quota Capsule — Antigravity & Codex 无界融屏实时额度 HUD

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
- **自由微调与内置引导**：
  - **左键拖拽**可自由调整停靠位置，Antigravity 与 Codex 各自独立记忆相对偏移。
  - **右键菜单**支持「立即刷新额度」「始终显示」「重置当前窗口位置」「检查更新」「退出额度胶囊」；若电脑尚未安装或未登录官方 `agy`，右键菜单会自动显示一键安装/登录引导。
- **远程自动检查更新**：
  - 后台每 6 小时静默检查 GitHub Releases 最新版本；有新版本时胶囊右侧浮现极简 `↑` 提示，右键一键即可安全下载、校验 PE 文件头并完成原地自更新重启。

## 快速使用（Windows 10 / 11）

### 方式一：双击一键安装（推荐，开启双端自动联动）
直接双击根目录的 **`一键安装.bat`**（或在终端运行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1`）：
- 自动检测并按需安装官方 Antigravity CLI（`agy`）；
- 自动配置 Antigravity 与 Codex 联动启停；
- 卸载时直接双击 **`一键卸载.bat`** 即可干净移除。

### 方式二：绿色单文件免安装试用
直接将 `dist\QuotaCapsule.exe` 发给朋友，双击即可直接运行（无需 Node.js，无需任何脚本）。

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
