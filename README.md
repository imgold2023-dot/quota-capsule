<div align="center">

# Quota Capsule

**Antigravity 2.0 · OpenAI Codex · VS Code · Claude Code 原生无界融屏实时额度 HUD**

简体中文 | [English](README_EN.md)

[![Latest Release](https://img.shields.io/github/v/release/imgold2023-dot/quota-capsule?style=flat-square&color=10b981)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%26%20macOS-0078d4?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Clients](https://img.shields.io/badge/Clients-Antigravity%20%7C%20Codex%20%7C%20VS%20Code%20%7C%20Claude%20Code-6366f1?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Size](https://img.shields.io/badge/Win%20Single%20Binary-~174%20KB-8b5cf6?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square)](LICENSE)

</div>

在 Windows 和 macOS 上查看 AI 编程工具的剩余额度和重置时间。 Windows 使用原生 WPF 单文件，macOS 使用 Swift 菜单栏应用。

## [v3.3.0 · 订阅到期倒计时与临期预警](https://github.com/imgold2023-dot/quota-capsule/releases/tag/v3.3.0)

- **订阅到期剩余天数展示（Windows & macOS 双端）**：悬停详情卡（macOS 展开详情卡）新增订阅有效期剩余天数展示（如 `剩 6 天到期`）。
- **零配置自动识别 + 全客户端手动设置**：自动从本地官方认证信息离线读取 **OpenAI Codex**（Pro / Plus / Team）与 **GitHub Copilot** 付费订阅的到期天数与套餐类型（严格排除免费配额重置误报）；同时支持在右键菜单（macOS 详情卡）为任意客户端手动设置到期日，并支持**到期后按月自动顺延**（自动适配大小月与闰年月底）。
- **临期轻量提醒角标（≤3 天）**：平时主悬浮胶囊保持 100% 极简无角标；仅在剩余 `≤ 3 天`（含今日到期与刚过期）时在主胶囊旁显示轻量琥珀黄/珊瑚红角标（`Micro Rings` 极微圆环模式下叠放 `6.5px` 提醒圆点，横向宽度零膨胀）。
- **MCP 与无感静默体验优化**：`get_quota_status` 同步输出 `subscription` 字段；调用 `agy usage --json` 时默认禁用后台自检避免命令框闪现。

## 视觉预览

<p align="center">
  <img src="docs/assets/demo-v2.8.gif" width="640" alt="Quota Capsule v2.8.0 动态演示：Ghost HUD、悬停倒计时微卡、Mechanical LED 与极微品牌圆环" />
</p>

| 无界融屏（Ghost HUD）+ 悬停满血倒计时微卡 | 精密刻度（Mechanical LED）& 极微品牌圆环（Micro Rings） |
| :---: | :---: |
| <img src="docs/assets/preview-zh-hud-card.png" width="420" alt="Ghost HUD 与悬停倒计时微卡" /> | <img src="docs/assets/preview-mechanical-and-micro.png" width="420" alt="Mechanical LED 与极微品牌圆环" /> |

### macOS 特供版（Dynamic Notch 灵动极光岛 · Apple Glass · Pro HUD · 实时 Menu Bar 圆环）

<p align="center">
  <img src="docs/assets/mac-preview.png" width="760" alt="Quota Capsule macOS 特供版预览：Dynamic Notch 灵动极光岛、Apple Glass 液态毛玻璃、Pro HUD 专业仪表与 Menu Bar 实时动态额度圆环" />
</p>

## 核心特性（v3.3.0）

- **五种同级高颜值形态（Windows）+ 三套 Mac 特供风格（macOS）**：
  - **无界融屏（Ghost HUD，默认）**：平时透明无边框直接融进宿主顶栏，实时像素采样自动适配深浅底色与字色；品牌原色矢量图标，零视觉噪音。
  - **精密刻度（Mechanical LED）**：Teenage Engineering / Braun 工业设计语言，哑光铭牌 + 8 格分段式微型 LED 能量柱 + 等宽工业数字。
  - **苹果玻璃（Apple Glass）**：通透液态霜化药丸玻璃 + 顶部冷白镜面反光 + 左上亮白至右下冰海蓝三色折射描边 + 发光品牌圆点，深浅主题双精调（Windows & macOS 双端同款）。
  - **极客终端（Retro Terminal）**：深邃 CRT 微边框 + 等宽磷光 ASCII 能量条 `[██████░░] 82%`，极客感拉满。
  - **极微圆环（Micro Rings）**：平级第 5 套外观，仅保留 22×22 px 抗锯齿进度圆环与居中纯矢量品牌图标；支持**左键双击**在全部 5 套外观间丝滑循环切换。
  - **macOS 专属灵动极光岛（Dynamic Notch）+ 实时动态圆环系统托盘/菜单栏**：Windows 任务栏与 macOS Menu Bar 均配备实时动态进度圆环图标（翡翠绿 / 琥珀黄 / 珊瑚红三段预警），随时一键召回与切换风格。
- **悬停 0.4s「满血重置倒计时 & 消耗速度预测」微卡**：
  - 平时零打扰；鼠标轻停 0.4 秒即在下方柔和滑出微型卡片，展示各模型主池与周池的精确重置倒计时、最近同步时间，以及基于近 30 分钟实时斜率计算的**见底速度预测（Burn Rate）**——若按当前速度将在下次重置前提前耗尽，自动高亮琥珀色提醒。
- **低额度温和呼吸微光提醒**：
  - 当任意模型池剩余额度跌破 **20%** 时，在全部视觉形态下自动启用克制的暖红正弦呼吸微光——不弹窗、不打断编码思路，余光一眼即察觉。
- **全屏 2D 纯净透视自动避让 + 动态宽度自适配**：
  - 通过 `PrintWindow` 纯净透视宿主界面（不含胶囊自身），按当前皮肤真实宽度精准避开标签页与 `⋮` 按钮；
  - 当所处区域连续空白被窗口压缩到放不下完整态时，自动切换为**极微圆环**形态（并与右键菜单勾选状态实时联动）；空间恢复宽敞后**原地舒展**不突兀跨区跳跃；满栏无空位时自动浮现同色防重影底板。
- **轻盈磁吸滑轨 + 皮肤专属边缘吸附光影 + 侧边竖排锁定**：
  - 4 套皮肤分别配备专属的边缘吸附引导与落锁闪耀动画（Ghost 羽化极光丝带 / Mechanical 11 颗 LED 游标灯阵 / Glass 三色棱镜色散光波 / Terminal CRT 磷光激光括号）；
  - 吸附左右侧边缘自动切换为紧凑上下结构并保持锁定，仅在主动吸附顶部或底部时恢复横排。
- **四大主流 AI 编程客户端官方实时通道 & 联动启停**：
  - **Antigravity 2.0**：每 20 秒后台调用官方 `agy usage --json`（直接复用本机凭据，无过期旧缓存误闪）。
  - **OpenAI Codex**：Windows 每 15 秒后台调用 `codex app-server --stdio`（`account/rateLimits/read`）。
  - **VS Code（智能多扩展聚合）**：自动扫描本机已安装的 `openai.chatgpt`（Codex）、`anthropic.claude` 与 `github.copilot` 扩展，同框聚合展示真实剩余额度（完美兼容 GitHub Copilot Pro 与 Free 账号，复用本机 `gh auth token` 或 Copilot 凭据）。
  - **Claude Code**：自动识别终端与 VS Code 中运行的 Claude Code 会话，通过本地 OAuth 凭据实时查询 5 小时与 7 天周池剩余额度及重置时间。
  - 4 大客户端各自独立保存悬浮坐标与横竖排停靠状态；随客户端窗口自动显隐、自动联动启停，不进任务栏、不进 `Alt+Tab`、不抢键盘焦点。
- **系统语言自动中英双语 & 安全加固静默自更新**：
  - 根据 Windows 显示语言自动切换中文 / English（亦支持命令行 `--lang=en` / `--lang=zh` 或环境变量 `QUOTA_CAPSULE_LANG` 手动指定）；
  - 后台每 6 小时静默检查 GitHub Releases，强制 TLS 1.2+、下载 URL 与重定向官方域名白名单校验、PE 文件头与 **SHA256 哈希强校验**、批处理路径防注入及只读属性剥离，安全策略详见 [`SECURITY.md`](SECURITY.md)。

## 快速安装（Windows 10 / 11 & macOS 13+）

### macOS（Apple Silicon，纯 Swift 原生 `.app`）

```bash
curl -fsSL https://raw.githubusercontent.com/imgold2023-dot/quota-capsule/main/macos/install-macos.sh | bash
```

> 自动下载最新 `QuotaCapsule-macOS-arm64.zip`、校验 SHA256 并安装到 `/Applications/QuotaCapsule.app`；顶部 Menu Bar 实时动态圆环零权限开箱即用。

### Windows 10 / 11

> [!TIP]
> **为什么双击后桌面上没立刻看到它？**
> Quota Capsule 采用「随客户端智能显隐」设计，**仅当 Antigravity 2.0 或 OpenAI Codex 窗口处于前台时自动显现**，切到其他软件会自动隐身、两款客户端全部关闭后自动退出。下载双击 `QuotaCapsule.exe` 后，**切回 Antigravity 或 Codex 窗口即可在顶栏看到它**；如果想在桌面常驻显示，右键胶囊勾选「**始终显示**」即可。

> **开源透明说明**：本工具为 **Windows 10/11 原生 WPF 桌面悬浮 HUD**（零 Node.js 依赖）。全部 C# 源码公开于 [`capsule/QuotaCapsule.cs`](capsule/QuotaCapsule.cs)，可使用 Windows 内置 .NET 运行 `.\capsule\build-capsule.ps1` 自行从源码复现编译。

### 方式一：Antigravity 官方插件命令一键安装
```powershell
agy plugin install https://github.com/imgold2023-dot/quota-capsule
```

### 方式二：Codex 官方插件市场一键安装
```powershell
codex plugin marketplace add imgold2023-dot/quota-capsule
codex plugin add quota-capsule@quota-capsule
```

### 方式三：通过 Scoop 包管理器一键安装
```powershell
scoop bucket add quota-capsule https://github.com/imgold2023-dot/quota-capsule
scoop install quota-capsule/quota-capsule
```

### 方式四：绿色单文件免安装试用（最快体验）
直接从 [Releases](https://github.com/imgold2023-dot/quota-capsule/releases/latest) 下载 **`QuotaCapsule.exe`**（约 174 KB），双击即可运行，支持后台无感自动更新。

### 方式五：本地脚本一键配置双端联动
下载仓库 ZIP 解压后直接双击 **`一键安装.bat`**（或在终端运行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1`）：
- 自动检测并按需安装官方 `agy` CLI；
- 自动配置 Antigravity 与 Codex 联动启停；
- 卸载时直接双击 **`一键卸载.bat`** 即可干净移除。

## MCP Server 协议与工具说明

除原生桌面悬浮 HUD 外，`QuotaCapsule.exe --mcp-launcher` 内置完整的 **Model Context Protocol (MCP, `stdio` JSON-RPC 2.0)** 服务端，支持 AI Agent 直接通过标准 MCP 协议查询本机实时额度与胶囊状态：

### 暴露的 MCP Tools
| 工具名称 | 参数 | 功能说明 |
| :--- | :--- | :--- |
| `get_quota_status` | `client` (`"all"` \| `"antigravity"` \| `"codex"`, 可选) | 实时获取 Antigravity 2.0 与 OpenAI Codex 各模型池剩余百分比、周池与重置时间 JSON |
| `get_capsule_status` | 无 | 返回悬浮胶囊运行状态、当前版本、激活皮肤与停靠边缘偏好 |
| `capsule_ping` | 无 | 确保 Windows 悬浮额度胶囊进程处于运行状态 |

### 暴露的 MCP Resources
- `quota://live/status`（`application/json`）：直接读取 Antigravity 与 Codex 的最新实时剩余额度快照。

### MCP 客户端标准配置示例
```json
{
  "mcpServers": {
    "quota-capsule": {
      "command": "QuotaCapsule.exe",
      "args": ["--mcp-launcher"]
    }
  }
}
```

### Glama MCP 收录主页
你也可以在 [Glama MCP Server 目录](https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule) 浏览本服务的工具列表、质量评分，或通过 [MCP Inspector](https://glama.ai/mcp/inspector) 在线查阅：

<a href="https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule">
  <img width="380" height="200" src="https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule/badge" alt="Quota Capsule MCP server" />
</a>

## 项目结构

```text
quota-capsule/
├── .antigravity-plugin/
│   └── plugin.json                 # Antigravity 官方插件清单
├── .agents/plugins/
│   └── marketplace.json            # Codex 官方插件市场索引
├── plugins/quota-capsule/          # Codex 自包含插件包目录
│   ├── .codex-plugin/plugin.json
│   ├── .mcp.json
│   ├── assets/logo.svg
│   └── dist/QuotaCapsule.exe
├── mcp_config.json                 # Antigravity 零 Node 联动配置
├── dist/QuotaCapsule.exe           # ~174 KB 纯原生单文件悬浮胶囊
├── macos/                         # Swift · macOS
├── capsule/
│   ├── QuotaCapsule.cs             # Windows 原生 WPF 完整源码
│   └── build-capsule.ps1           # 使用系统自带 .NET csc.exe 编译
├── docs/assets/                    # 双语高清预览图
├── 一键安装.bat / install.ps1       # 一键安装并配置双端联动
└── 一键卸载.bat / uninstall.ps1     # 一键干净卸载
```

## 许可证与版权声明 / License & Copyright

Copyright (c) 2026 **imgold2023-dot**. Licensed under the [MIT License](LICENSE).
使用、修改或二次分发本项目源码及产物时，请保留原作者版权声明与 [LICENSE](LICENSE) 协议文本。
