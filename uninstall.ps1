<#
.SYNOPSIS
  干净卸载 Antigravity & Codex 实时额度悬浮胶囊（Quota Capsule）。
.DESCRIPTION
  关闭运行中的悬浮胶囊、移除 Antigravity 插件目录，并安全清理 Codex 配置中的联动启动项。
  可选使用 -PurgeData 一并删除本地位置偏好与缓存文件。
#>
param(
  [switch]$PurgeData
)

$ErrorActionPreference = 'Stop'

Write-Host "==> 正在停止运行中的 QuotaCapsule..." -ForegroundColor Cyan
Get-Process -Name "QuotaCapsule" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

# 1. 删除 Antigravity 插件目录
$pluginDir = Join-Path $env:USERPROFILE ".gemini\config\plugins\quota-bar"
if (Test-Path $pluginDir) {
  Remove-Item -Path $pluginDir -Recurse -Force
  Write-Host "已移除 Antigravity 插件目录：$pluginDir" -ForegroundColor Green
} else {
  Write-Host "未找到 Antigravity 插件目录，已跳过。" -ForegroundColor Gray
}

# 2. 安全移除 ~/.codex/config.toml 中的 [mcp_servers.quota-capsule] 区块
$codexConfig = Join-Path $env:USERPROFILE ".codex\config.toml"
if (Test-Path $codexConfig) {
  $lines = Get-Content -Path $codexConfig -Encoding UTF8
  $outLines = New-Object System.Collections.Generic.List[string]
  $skipping = $false
  $removed = $false

  foreach ($line in $lines) {
    if ($line -match '^\s*\[mcp_servers\.quota-capsule\]\s*$') {
      $skipping = $true
      $removed = $true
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

  if ($removed) {
    $trimmedText = (($outLines -join "`r`n").TrimStart([char]0xFEFF).TrimEnd()) + "`r`n"
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($codexConfig, $trimmedText, $utf8NoBom)
    Write-Host "已从 ~/.codex/config.toml 中安全移除 [mcp_servers.quota-capsule]。" -ForegroundColor Green
  } else {
    Write-Host "~/.codex/config.toml 中未发现联动配置，已跳过。" -ForegroundColor Gray
  }
}

# 3. 顺手确保注册表无任何遗留项
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Get-ItemProperty -Path $runKey -Name "AntigravityQuotaCapsule" -ErrorAction SilentlyContinue) {
  Remove-ItemProperty -Path $runKey -Name "AntigravityQuotaCapsule" -ErrorAction SilentlyContinue
  Write-Host "已清理旧注册表自启项。" -ForegroundColor Green
}

# 4. 可选删除数据与偏好目录
if ($PurgeData) {
  $dataDir = Join-Path $env:USERPROFILE ".gemini\antigravity\plugin_data\quota-bar"
  if (Test-Path $dataDir) {
    Remove-Item -Path $dataDir -Recurse -Force
    Write-Host "已清理本地缓存与位置偏好目录：$dataDir" -ForegroundColor Green
  }
}

Write-Host "`n卸载完成！（官方 agy CLI 若无需保留可自行删除 $env:LOCALAPPDATA\agy\bin\agy.exe）" -ForegroundColor Green
