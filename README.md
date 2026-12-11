<div align="center">

# Quota Capsule

**Antigravity 2.0 & OpenAI Codex 原生无界融屏实时额度 HUD**

简体中文 | [English](README_EN.md)

[![Latest Release](https://img.shields.io/github/v/release/imgold2023-dot/quota-capsule?style=flat-square&color=10b981)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078d4?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Clients](https://img.shields.io/badge/Clients-Antigravity%20%26%20Codex-6366f1?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Size](https://img.shields.io/badge/Single%20Binary-~122%20KB-8b5cf6?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square)](LICENSE)

</div>

纯原生单文件 Windows WPF 悬浮额度胶囊（仅约 **122 KB**，**无需 Node.js、无冗余侧边栏、不写 Windows 注册表开机自启**）。平时完全透明无边框融进 **Antigravity 2.0** 或 **OpenAI Codex** 窗口边缘，抬眼即见模型剩余额度与满血重置倒计时。

## 视觉预览

<p align="center">
  <img src="docs/assets/demo-v2.8.gif" width="640" alt="Quota Capsule v2.8.0 动态演示：Ghost HUD、悬停倒计时微卡、Mechanical LED 与极微品牌圆环" />
</p>

| 无界融屏（Ghost HUD）+ 悬停满血倒计时微卡 | 精密刻度（Mechanical LED）& 极微品牌圆环（Micro Rings） |
| :---: | :---: |
| <img src="docs/assets/preview-zh-hud-card.png" width="420" alt="Ghost HUD 与悬停倒计时微卡" /> | <img src="docs/assets/preview-mechanical-and-micro.png" width="420" alt="Mechanical LED 与极微品牌圆环" /> |

## 核心特性（v2.8.0）

- **三套高颜值形态，随空间与审美自由切换**：
  - **无界融屏（Ghost HUD，默认）**：平时透明无边框直接融进宿主顶栏，实时像素采样自动适配深浅底色与字色；品牌原色矢量图标，零视觉噪音。
  - **精密刻度（Mechanical LED）**：Teenage Engineering / Braun 工业设计语言，哑光铭牌 + 8 格分段式微型 LED 能量柱 + 等宽工业数字。
  - **极微圆环（Micro Rings）**：仅保留 22×22 px 等大抗锯齿进度圆环与 11×11 px 居中纯矢量品牌图标（Gemini 蓝紫四芒星 / Claude 陶土橙星芒 / Codex 菱形徽标），极致节省顶栏空间。
  - 支持**左键双击**或**右键「外观风格 ›」二级菜单**带平滑动画切换。
- **悬停 0.4s「满血重置倒计时」微卡**：
  - 平时零打扰；鼠标轻停 0.4 秒即在下方柔和滑出微型卡片，展示各模型主池与周池的精确重置倒计时（如 `3h 9m 后恢复`、`周池剩余 68% · 6天 1h 后恢复`）及最近同步时间，底层鼠标穿透不挡操作。
- **低额度温和呼吸微光提醒**：
  - 当任意模型池剩余额度跌破 **20%** 时，在 Ghost / Mechanical / Micro 三套形态下自动启用克制的暖红正弦呼吸微光——不弹窗、不打断编码思路，余光一眼即察觉。
- **全屏 2D 纯净透视自动避让 + 自动缩放**：
  - 通过 `PrintWindow` 纯净透视宿主界面（不含胶囊自身），结合局部像素梯度检测精准避开标签页与 `⋮` 按钮；
  - 当所处区域连续空白被窗口压缩到放不下完整态时，自动切换为**极微圆环**形态（并与右键菜单勾选状态实时联动）；空间恢复宽敞后**原地舒展**不突兀跨区跳跃；满栏无空位时自动浮现同色防重影底板。
- **轻盈磁吸滑轨 + 极光边缘光影 + 侧边竖排锁定**：
  - 拖拽贴近窗口四边时，独立透明覆盖层泛起柔和的五段羽化极光丝带与半月漫反射光晕，松手弹性落锁；
  - 吸附左右侧边缘自动切换为紧凑上下结构并保持锁定，仅在主动吸附顶部或底部时恢复横排。
- **双端官方实时通道 & 联动启停**：
  - **Antigravity 端**：每 20 秒后台调用官方 `agy usage --json`（直接复用本机凭据，无过期旧缓存误闪）。
  - **Codex 端**：每 15 秒后台调用 Codex 官方 `codex app-server --stdio`（`account/rateLimits/read`）。
  - 随 Antigravity / Codex 窗口自动显隐、自动联动启停；不进任务栏、不进 `Alt+Tab`、不抢键盘焦点。
- **系统语言自动中英双语 & 静默原子自更新**：
  - 根据 Windows 显示语言自动切换中文 / English（亦支持命令行 `--lang=en` / `--lang=zh` 或环境变量 `QUOTA_CAPSULE_LANG` 手动指定）；
  - 后台每 6 小时静默检查 GitHub Releases，完成 PE 校验、只读属性剥离与原子热替换重启，全程零弹窗打扰。

## 快速安装（Windows 10 / 11）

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
直接从 [Releases](https://github.com/imgold2023-dot/quota-capsule/releases/latest) 下载 **`QuotaCapsule.exe`**（约 122 KB），双击即可运行，支持后台无感自动更新。

### 方式五：本地脚本一键配置双端联动
下载仓库 ZIP 解压后直接双击 **`一键安装.bat`**（或在终端运行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1`）：
- 自动检测并按需安装官方 `agy` CLI；
- 自动配置 Antigravity 与 Codex 联动启停；
- 卸载时直接双击 **`一键卸载.bat`** 即可干净移除。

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
├── dist/QuotaCapsule.exe           # ~122 KB 纯原生单文件悬浮胶囊
├── capsule/
│   ├── QuotaCapsule.cs             # Windows 原生 WPF 完整源码
│   └── build-capsule.ps1           # 使用系统自带 .NET csc.exe 编译
├── docs/assets/                    # 双语高清预览图
├── 一键安装.bat / install.ps1       # 一键安装并配置双端联动
└── 一键卸载.bat / uninstall.ps1     # 一键干净卸载
```

## License

[MIT](LICENSE)
