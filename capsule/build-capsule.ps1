$ErrorActionPreference = 'Stop'

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
  throw "未找到 C# 编译器: $csc"
}

$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$src = Join-Path $PSScriptRoot "QuotaCapsule.cs"
$outDir = Join-Path $PSScriptRoot "..\dist"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outExe = Join-Path $outDir "QuotaCapsule.exe"

# 如果旧进程正在运行，先优雅关闭并等待句柄释放以便覆盖编译
Get-Process -Name "QuotaCapsule" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 400

& $csc `
  /nologo `
  /target:winexe `
  /optimize+ `
  /utf8output `
  /out:$outExe `
  /reference:"$wpfDir\PresentationCore.dll" `
  /reference:"$wpfDir\PresentationFramework.dll" `
  /reference:"$wpfDir\WindowsBase.dll" `
  /reference:System.Xaml.dll `
  /reference:System.Runtime.Serialization.dll `
  /reference:System.Windows.Forms.dll `
  /reference:System.Drawing.dll `
  $src

if ($LASTEXITCODE -ne 0) {
  throw "QuotaCapsule 编译失败，退出码 $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Output "编译成功: $($info.FullName) ($([Math]::Round($info.Length / 1KB, 1)) KB)"

# 同步一份到 Codex 自包含插件包目录，确保双市场二进制版本完全一致
$codexPluginDist = Join-Path $PSScriptRoot "..\plugins\quota-capsule\dist"
if (Test-Path (Join-Path $PSScriptRoot "..\plugins\quota-capsule")) {
  New-Item -ItemType Directory -Force -Path $codexPluginDist | Out-Null
  Copy-Item -Path $outExe -Destination (Join-Path $codexPluginDist "QuotaCapsule.exe") -Force
}
