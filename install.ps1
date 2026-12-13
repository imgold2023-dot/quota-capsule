<#
.SYNOPSIS
  一键安装 Antigravity & Codex 实时额度悬浮胶囊（Quota Capsule，纯原生零 Node.js 依赖）。
.DESCRIPTION
  自动完成以下操作（不写 Windows 注册表开机自启，仅随客户端联动启停）：
  1. 检测并在需要时安装官方 Antigravity CLI (agy)，用于 Antigravity 实时额度同步；
  2. 复用或使用系统自带 .NET 编译单文件 QuotaCapsule.exe；
  3. 自动为 Antigravity 与 Codex（若本机已安装）配置无面板联动启停；
  4. 若 Antigravity 或 Codex 当前正在运行，立即拉起悬浮胶囊。
#>
param(
  [switch]$SkipAgyInstall,
  [switch]$ForceRebuild
)

$ErrorActionPreference = 'Stop'
$rootDir = $PSScriptRoot

function Write-Step($msg) {
  Write-Host "`n==> $msg" -ForegroundColor Cyan
}

function Find-AgyBinary {
  $defaultPath = Join-Path $env:LOCALAPPDATA "agy\bin\agy.exe"
  if (Test-Path $defaultPath) { return $defaultPath }
  $cmd = Get-Command agy -ErrorAction SilentlyContinue
  if ($cmd) { return $cmd.Source }
  return $null
}

Write-Host "==========================================" -ForegroundColor DarkGray
Write-Host "  Quota Capsule 一键安装程序 (Windows)    " -ForegroundColor White
Write-Host "  纯原生单文件 · Antigravity + Codex 实时  " -ForegroundColor Gray
Write-Host "==========================================" -ForegroundColor DarkGray

# 1. 检查并按需安装官方 Antigravity CLI (agy)
Write-Step "1/4 检查官方 Antigravity CLI (agy)"
$agyPath = Find-AgyBinary
if ($agyPath) {
  Write-Host "已检测到官方 agy：$agyPath" -ForegroundColor Green
} elseif ($SkipAgyInstall) {
  Write-Host "已按参数跳过 agy 安装（Codex 端不受影响；Antigravity 端后续可在胶囊右键菜单一键补装）。" -ForegroundColor Yellow
} else {
  Write-Host "未检测到官方 Antigravity CLI (agy)，正在从官方源自动安装..." -ForegroundColor Yellow
  try {
    Invoke-RestMethod -Uri "https://antigravity.google/cli/install.ps1" | Invoke-Expression
    $agyPath = Find-AgyBinary
    if ($agyPath) {
      Write-Host "官方 agy 安装成功：$agyPath" -ForegroundColor Green
    } else {
      Write-Host "警告：未能验证 agy 安装结果，后续可在胶囊右键菜单中一键重试。" -ForegroundColor Yellow
    }
  } catch {
    Write-Host "警告：自动安装 agy 失败（$($_.Exception.Message)）。将继续完成其余安装，稍后可在胶囊右键菜单重试。" -ForegroundColor Yellow
  }
}

# 2. 准备 QuotaCapsule.exe（零 Node.js 依赖）
Write-Step "2/4 准备原生悬浮胶囊 QuotaCapsule.exe"
$distExe = Join-Path $rootDir "dist\QuotaCapsule.exe"
if ($ForceRebuild -or -not (Test-Path $distExe)) {
  Write-Host "正在使用系统内置 .NET 编译器编译 QuotaCapsule.exe..." -ForegroundColor Gray
  & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $rootDir "capsule\build-capsule.ps1")
  if ($LASTEXITCODE -ne 0) { throw "QuotaCapsule 编译失败" }
} else {
  Write-Host "检测到现成 QuotaCapsule.exe，跳过重复编译。" -ForegroundColor Green
}

# 3. 部署 Antigravity 联动触发器（无侧边栏/右侧面板）
Write-Step "3/4 部署 Antigravity 联动配置"
Get-Process -Name "QuotaCapsule" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 350

$pluginRoot = Join-Path $env:USERPROFILE ".gemini\config\plugins\quota-bar"
$distTargetDir = Join-Path $pluginRoot "dist"
$assetsDir = Join-Path $pluginRoot "assets"
$agMetaDir = Join-Path $pluginRoot ".antigravity-plugin"

New-Item -ItemType Directory -Force -Path $pluginRoot, $distTargetDir, $assetsDir, $agMetaDir | Out-Null

# 清理旧版残留文件（保留根目录避免目录句柄占用报错）
foreach ($legacy in @("hooks.json", "bin")) {
  $legacyPath = Join-Path $pluginRoot $legacy
  if (Test-Path $legacyPath) {
    Remove-Item -Path $legacyPath -Recurse -Force -ErrorAction SilentlyContinue
  }
}

Copy-Item -Path (Join-Path $rootDir ".antigravity-plugin\plugin.json") -Destination (Join-Path $agMetaDir "plugin.json") -Force
Copy-Item -Path (Join-Path $rootDir "README.md") -Destination (Join-Path $pluginRoot "README.md") -Force
Copy-Item -Path (Join-Path $rootDir "assets\logo.svg") -Destination (Join-Path $assetsDir "logo.svg") -Force
Copy-Item -Path $distExe -Destination (Join-Path $distTargetDir "QuotaCapsule.exe") -Force

$capsuleExe = Join-Path $distTargetDir "QuotaCapsule.exe"
# Antigravity 不展开 mcp_config.json 中 command 字段的 ${PLUGIN_ROOT}，安装时直接写入解析后的绝对路径（零 cmd.exe，无黑框闪现）
$escapedCapsuleExe = $capsuleExe.Replace('\', '\\')
$mcpJson = "{`r`n  `"mcpServers`": {`r`n    `"quota`": {`r`n      `"command`": `"$escapedCapsuleExe`",`r`n      `"args`": [`"--mcp-launcher`"]`r`n    }`r`n  }`r`n}`r`n"
$utf8NoBomInit = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $pluginRoot "mcp_config.json"), $mcpJson, $utf8NoBomInit)
Write-Host "已部署至：$capsuleExe" -ForegroundColor Green

# 4. 自动检测并更新 Codex 联动配置（纯 exe 零 Node.js）
Write-Step "4/4 检测并配置 Codex 联动启动"
$codexConfig = Join-Path $env:USERPROFILE ".codex\config.toml"
if (Test-Path $codexConfig) {
  $lines = Get-Content -Path $codexConfig -Encoding UTF8
  $outLines = New-Object System.Collections.Generic.List[string]
  $skipping = $false
  foreach ($line in $lines) {
    if ($line -match '^\s*\[mcp_servers\.quota-capsule\]\s*$') {
      $skipping = $true
      continue
    }
    if ($skipping) {
      if ($line -match '^\s*\[') {
        $skipping = $false
        $outLines.Add($line)
      }
      continue
    }
    $outLines.Add($line)
  }

  $backupPath = "$codexConfig.bak-quota-capsule"
  if (-not (Test-Path $backupPath)) {
    Copy-Item -Path $codexConfig -Destination $backupPath -Force
  }

  $cleanBody = ($outLines -join "`r`n").TrimStart([char]0xFEFF).TrimEnd()
  $tomlBlock = "`r`n`r`n[mcp_servers.quota-capsule]`r`ncommand = '$capsuleExe'`r`nargs = ['--mcp-launcher']`r`n"
  $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
  [System.IO.File]::WriteAllText($codexConfig, ($cleanBody + $tomlBlock), $utf8NoBom)
  Write-Host "已为 Codex 配置纯 exe 联动启动项（无 BOM UTF-8，零 Node.js 依赖）。" -ForegroundColor Green
} else {
  Write-Host "未检测到本机 Codex 配置文件，已跳过 Codex 联动配置。" -ForegroundColor Gray
}

# 若当前在 Antigravity 环境内，优先通知宿主刷新联动器（直接拉起在用户真实交互桌面）
$refreshedByHost = $false
if ($env:ANTIGRAVITY_LS_ADDRESS -and $env:ANTIGRAVITY_CSRF_TOKEN) {
  try {
    $headers = @{
      "Content-Type" = "application/json"
      "x-codeium-csrf-token" = $env:ANTIGRAVITY_CSRF_TOKEN
      "Connect-Protocol-Version" = "1"
    }
    Invoke-RestMethod -Uri "http://$($env:ANTIGRAVITY_LS_ADDRESS)/exa.language_server_pb.LanguageServerService/RefreshMcpServers" -Method Post -Headers $headers -Body '{"serverName":"quota-capsule_quota"}' | Out-Null
    Invoke-RestMethod -Uri "http://$($env:ANTIGRAVITY_LS_ADDRESS)/exa.language_server_pb.LanguageServerService/RefreshMcpServers" -Method Post -Headers $headers -Body '{"serverName":"quota-bar_quota"}' | Out-Null
    Start-Sleep -Milliseconds 1500
    $refreshedByHost = $true
  } catch {
  }
}

# 仅在独立桌面环境（非 Antigravity 后台刷新）且尚无实例时，拉起悬浮胶囊
$agAlive = @(Get-Process -Name "Antigravity" -ErrorAction SilentlyContinue).Count -gt 0
$cxAlive = @(Get-Process -Name "codex" -ErrorAction SilentlyContinue).Count -gt 0
if (-not $refreshedByHost -and ($agAlive -or $cxAlive) -and @(Get-Process -Name "QuotaCapsule" -ErrorAction SilentlyContinue).Count -eq 0) {
  Start-Process -FilePath $capsuleExe
  Start-Sleep -Milliseconds 800
}
if (@(Get-Process -Name "QuotaCapsule" -ErrorAction SilentlyContinue).Count -gt 0) {
  Write-Host "`n悬浮胶囊已立即启动并运行中！" -ForegroundColor Green
}

Write-Host "`n安装完成！" -ForegroundColor Green
Write-Host "  • 纯原生无面板：不占用 Antigravity 侧边栏或右侧面板，只在窗口顶部显示悬浮胶囊。" -ForegroundColor Gray
Write-Host "  • 双端联动启停：打开 Antigravity 或 Codex 自动出现，两软件全部关闭后自动退出（不写注册表）。" -ForegroundColor Gray
Write-Host "  • 交互提示：左键拖动调整位置（双端各自记忆）；右键菜单可刷新、常驻、安装 agy 或退出。" -ForegroundColor Gray
