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
  $src

if ($LASTEXITCODE -ne 0) {
  throw "QuotaCapsule 编译失败，退出码 $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Output "编译成功: $($info.FullName) ($([Math]::Round($info.Length / 1KB, 1)) KB)"
