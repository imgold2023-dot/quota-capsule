<div align="center">

# Quota Capsule

**Native Borderless Real-Time Quota HUD for Antigravity 2.0 · OpenAI Codex · VS Code · Claude Code**

[简体中文](README.md) | English

[![Latest Release](https://img.shields.io/github/v/release/imgold2023-dot/quota-capsule?style=flat-square&color=10b981)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%26%20macOS-0078d4?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Clients](https://img.shields.io/badge/Clients-Antigravity%20%7C%20Codex%20%7C%20VS%20Code%20%7C%20Claude%20Code-6366f1?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule)
[![Size](https://img.shields.io/badge/Win%20Single%20Binary-~174%20KB-8b5cf6?style=flat-square)](https://github.com/imgold2023-dot/quota-capsule/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square)](LICENSE)

</div>

Track remaining AI coding quotas and reset times on Windows and macOS. Windows uses a standalone WPF executable. macOS uses a native Swift menu bar app.

## [v3.3.0 · Subscription Expiry Countdown & Alerts](https://github.com/imgold2023-dot/quota-capsule/releases/tag/v3.3.0)

- **Subscription Expiry Countdown (Windows & macOS)**: Hover details card (and macOS expanded popover) now displays remaining subscription days (e.g. `Expires in 6d`).
- **Auto-Detection + Manual Monthly Auto-Roll**: Automatically reads official subscription expiry and plan tier offline for **OpenAI Codex** (Pro / Plus / Team) and paid **GitHub Copilot** plans (filtering out free-tier monthly resets); also supports manual expiry configuration for any client with optional **monthly auto-roll** across short/leap months.
- **Restrained ≤3-Day Expiry Badge**: The compact HUD stays 100% minimal in normal periods and only shows a lightweight amber/coral badge when `≤ 3 days` remain (`Micro Rings` overlays a zero-width `6.5px` corner dot so narrow-header auto-dodge is unaffected).
- **MCP & Silent Polling Refinements**: `get_quota_status` now includes `subscription` metadata, and `agy` polling suppresses background updater console flashes.

## Visual Preview

<p align="center">
  <img src="docs/assets/demo-v2.8.gif" width="640" alt="Quota Capsule v2.8.0 Live Demo: Ghost HUD, Hover Countdown Card, Mechanical LED & Micro Rings" />
</p>

| Borderless Ghost HUD + Hover Reset Countdown Card | Mechanical LED & Micro Vector Rings |
| :---: | :---: |
| <img src="docs/assets/preview-en-hud-card.png" width="420" alt="Ghost HUD and Hover Reset Countdown Card" /> | <img src="docs/assets/preview-mechanical-and-micro.png" width="420" alt="Mechanical LED and Micro Vector Rings" /> |

### macOS Exclusive Edition (Dynamic Notch · Apple Glass · Pro HUD · Live Menu Bar Rings)

<p align="center">
  <img src="docs/assets/mac-preview.png" width="760" alt="Quota Capsule macOS Exclusive Preview: Dynamic Notch, Apple Glass, Pro HUD, Expanded Card & Live Menu Bar Quota Rings" />
</p>

## Key Features (v3.3.0)

- **Five Peer Visual Modes (Windows) + Three Signature macOS Styles**:
  - **Ghost HUD (Default)**: Completely borderless and transparent, sampling host window luminance in real time to adapt text contrast automatically with true-color brand vector icons.
  - **Mechanical LED**: Inspired by Teenage Engineering & Braun — matte metallic badge, 8-segment micro LED bars, and crisp monospaced readouts.
  - **Apple Glass**: Translucent liquid-frosted pill with specular top highlight, diagonal white-to-cyan refractive border, and glowing brand dots (available on both Windows & macOS).
  - **Retro Terminal**: Crisp CRT micro-border with monospaced phosphor ASCII energy bars `[██████░░] 82%`.
  - **Micro Rings**: First-class 5th peer visual style — ultra-compact 22×22 px anti-aliased progress rings with centered vector brand marks; **double-click** cycles cleanly across all 5 styles.
  - **Dynamic Notch (macOS Exclusive) + Live Dynamic Quota Ring Tray / Menu Bar**: Both Windows system tray and macOS Menu Bar display a real-time quota arc (Emerald / Amber / Coral Red) with one-click recall and quick controls.
- **0.4s Hover "Reset Countdown & Burn Rate" Micro-Card**:
  - Zero clutter at rest; gently hover for 0.4s to reveal a sleek, click-through dropdown card showing exact primary & weekly pool reset countdowns, last sync time, and real-time **burn-rate depletion forecasts** (highlighting in warm amber if your current pace will deplete before the next reset).
- **Subtle Low-Quota Breathing Glow (< 20%)**:
  - When any model pool drops below **20%**, all visual modes emit a restrained warm-red breathing glow — noticeable in your peripheral vision without popups or interruptions.
- **Full-Screen 2D Smart Avoidance & Dynamic Width Adaptation**:
  - Uses `PrintWindow` clean host capture and per-skin dynamic width measurement to stay clear of tabs and tiny toolbar icons (`⋮`).
  - Automatically compacts into **Micro Rings** when available space shrinks below the active skin's full width, and expands smoothly **in place** once space reopens.
- **Skin-Matched Magnetic Docking Animations & Vertical Side-Lock**:
  - Each visual skin has its own bespoke edge docking guide & snap shimmer (Ghost feathered aurora / Mechanical 11-LED caliper array / Glass prismatic dispersion wave / Terminal CRT laser brackets).
  - Docking to the left or right edge automatically switches to a compact vertical stack and stays locked vertically until docked back to the top or bottom.
- **Four Major AI Coding Clients & Automatic Lifecycle**:
  - **Antigravity 2.0**: Syncs every 20s via official `agy usage --json` using your existing local credentials.
  - **OpenAI Codex**: Windows syncs every 15s via `codex app-server --stdio` (`account/rateLimits/read`).
  - **VS Code (Smart Multi-Extension Aggregation)**: Automatically detects installed `openai.chatgpt` (Codex), `anthropic.claude`, and `github.copilot` extensions and displays combined real-time quotas side by side (supports both Copilot Pro and Free tiers via local Copilot credentials or `gh auth token`).
  - **Claude Code**: Detects Claude Code terminal and VS Code sessions and queries live 5-hour & 7-day OAuth quota pools.
  - Remembers independent position & vertical/horizontal layout per client; never shows in taskbar or `Alt+Tab`, never steals focus.
- **Auto Bilingual UI & Hardened Atomic Auto-Updates**:
  - Automatically switches between English and Simplified Chinese based on Windows UI language (or override via `--lang=en` / `--lang=zh` / `QUOTA_CAPSULE_LANG`).
  - Silently checks GitHub Releases every 6 hours with TLS 1.2+, strict GitHub Releases URL/redirect allowlist, PE header + **mandatory SHA256 integrity verification**, and batch path injection guards (see [`SECURITY.md`](SECURITY.md)).

## Quick Start (Windows 10 / 11 & macOS 13+)

### macOS (Apple Silicon, Native Swift `.app`)

```bash
curl -fsSL https://raw.githubusercontent.com/imgold2023-dot/quota-capsule/main/macos/install-macos.sh | bash
```

> Downloads the latest `QuotaCapsule-macOS-arm64.zip`, verifies its SHA256 checksum, installs `/Applications/QuotaCapsule.app`, and launches the live Menu Bar quota ring & Dynamic Notch with zero system permissions required.

### Windows 10 / 11

> [!TIP]
> **Why doesn't it appear immediately after double-clicking?**
> By design, Quota Capsule **follows your AI client automatically** — it only appears when an **Antigravity 2.0** or **OpenAI Codex** window is in the foreground, hides when you switch to other apps, and exits cleanly when both close. After launching `QuotaCapsule.exe`, simply **focus your Antigravity or Codex window** to see it on the title bar (or right-click the capsule → **Always Visible** to keep it pinned anywhere).

> **Source Transparency**: Pure native Windows 10/11 WPF desktop HUD with zero external runtime dependencies. Full C# source is in [`capsule/QuotaCapsule.cs`](capsule/QuotaCapsule.cs) and can be built directly with built-in .NET via `.\capsule\build-capsule.ps1`.

### Option 1: Install via Antigravity CLI
```powershell
agy plugin install https://github.com/imgold2023-dot/quota-capsule
```

### Option 2: Install via Codex Plugin Marketplace
```powershell
codex plugin marketplace add imgold2023-dot/quota-capsule
codex plugin add quota-capsule@quota-capsule
```

### Option 3: Install via Scoop
```powershell
scoop bucket add quota-capsule https://github.com/imgold2023-dot/quota-capsule
scoop install quota-capsule/quota-capsule
```

### Option 4: Portable Single Binary (Fastest Try)
Download **`QuotaCapsule.exe`** (~174 KB) from [Releases](https://github.com/imgold2023-dot/quota-capsule/releases/latest) and double-click to run (includes silent auto-updates).

### Option 5: Local One-Click Setup (Both Clients)
Download and extract the repo ZIP, then run:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```
To cleanly remove everything, run `.\uninstall.ps1`.

## MCP Server Tools & Resources

In addition to the native Windows floating HUD, `QuotaCapsule.exe --mcp-launcher` implements a full **Model Context Protocol (MCP, `stdio` JSON-RPC 2.0)** server so AI agents and MCP clients can inspect live model quotas directly:

### Exposed MCP Tools
| Tool | Arguments | Description |
| :--- | :--- | :--- |
| `get_quota_status` | `client` (`"all"` \| `"antigravity"` \| `"codex"`, optional) | Returns live remaining model quota percentages, secondary weekly pools, and reset timestamps as JSON. |
| `get_capsule_status` | *(none)* | Returns Quota Capsule HUD runtime state, version, active visual skin, and saved docking edge. |
| `capsule_ping` | *(none)* | Ensures the Windows floating Quota Capsule HUD process is running. |

### Exposed MCP Resources
- `quota://live/status` (`application/json`): Live JSON snapshot of remaining quotas for Antigravity 2.0 and OpenAI Codex.

### Standard MCP Client Configuration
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

### Glama MCP Server Listing
You can browse this server's tools, check its quality score, and inspect it via [MCP Inspector](https://glama.ai/mcp/inspector) on the [Glama MCP Directory](https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule):

<a href="https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule">
  <img width="380" height="200" src="https://glama.ai/mcp/servers/imgold2023-dot/quota-capsule/badge" alt="Quota Capsule MCP server" />
</a>

## Project Layout

```text
quota-capsule/
├── .antigravity-plugin/
│   └── plugin.json                 # Antigravity plugin manifest
├── .agents/plugins/
│   └── marketplace.json            # Codex plugin marketplace index
├── plugins/quota-capsule/          # Self-contained Codex plugin bundle
│   ├── .codex-plugin/plugin.json
│   ├── .mcp.json
│   ├── assets/logo.svg
│   └── dist/QuotaCapsule.exe
├── mcp_config.json                 # Zero-Node Antigravity lifecycle config
├── dist/QuotaCapsule.exe           # ~174 KB native single-binary HUD
├── macos/                         # Swift · macOS
├── capsule/
│   ├── QuotaCapsule.cs             # Complete Windows WPF source code
│   └── build-capsule.ps1           # Builds with built-in .NET csc.exe
├── docs/assets/                    # High-DPI bilingual preview screenshots
├── install.ps1 / 一键安装.bat       # One-click dual-client installer
└── uninstall.ps1 / 一键卸载.bat     # Clean uninstaller
```

## License & Copyright

Copyright (c) 2026 **imgold2023-dot**. Licensed under the [MIT License](LICENSE).
You may use, modify, and distribute this software freely provided the original copyright notice and [LICENSE](LICENSE) are preserved.
