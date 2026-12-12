$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase

$exePath = 'd:\AgM\Project\quota-bar\dist\QuotaCapsule.exe'
$asm = [System.Reflection.Assembly]::LoadFrom($exePath)
$i18n = $asm.GetType('AntigravityQuotaCapsule.I18n')
$winType = $asm.GetType('AntigravityQuotaCapsule.CapsuleWindow')
$hostEnum = $asm.GetType('AntigravityQuotaCapsule.HostClient')
$densityEnum = $asm.GetType('AntigravityQuotaCapsule.DisplayDensity')
$edgeEnum = $asm.GetType('AntigravityQuotaCapsule.DockEdge')
$claudeClientType = $asm.GetType('AntigravityQuotaCapsule.ClaudeCodeLiveClient')
$copilotClientType = $asm.GetType('AntigravityQuotaCapsule.CopilotLiveClient')
$mockCfgType = $asm.GetType('AntigravityQuotaCapsule.MockSandboxConfig')
$flags = [System.Reflection.BindingFlags]'NonPublic,Instance'

$results = New-Object System.Collections.ArrayList

# === SUITE 1: Claude Code Official Usage JSON Parser (5 boundary cases) ===
$parseClaude = $claudeClientType.GetMethod('ParseUsageJson')
$cNormal = $parseClaude.Invoke($null, @('{"five_hour":{"utilization":32.4,"resets_at":"2026-12-11T12:00:00Z"},"seven_day":{"utilization":18.0,"resets_at":"2026-12-17T00:00:00Z"}}'))
if (-not $cNormal.Ok -or $cNormal.Pools[0].RemainingPercent -ne 68 -or $cNormal.Pools[0].SecondaryNote -ne '/82%') { throw "CLAUDE_NORMAL_FAIL" }

$cLow = $parseClaude.Invoke($null, @('{"five_hour":{"utilization":88.2,"resets_at":"2026-12-11T10:30:00Z"},"seven_day":{"utilization":40.0,"resets_at":"2026-12-17T00:00:00Z"}}'))
if (-not $cLow.Ok -or $cLow.Pools[0].RemainingPercent -ne 12 -or $cLow.Pools[0].Status -ne 'critical') { throw "CLAUDE_LOW_FAIL" }

$cZero = $parseClaude.Invoke($null, @('{"five_hour":{"utilization":100,"resets_at":"2026-12-11T10:30:00Z"}}'))
if (-not $cZero.Ok -or $cZero.Pools[0].RemainingPercent -ne 0 -or $cZero.Pools[0].Status -ne 'critical') { throw "CLAUDE_ZERO_FAIL" }

$cSevenOnly = $parseClaude.Invoke($null, @('{"seven_day":{"utilization":25.0,"resets_at":"2026-12-17T00:00:00Z"}}'))
if (-not $cSevenOnly.Ok -or $cSevenOnly.Pools[0].RemainingPercent -ne 75 -or $cSevenOnly.Pools[0].Subtitle -ne '7d') { throw "CLAUDE_SEVEN_ONLY_FAIL" }

$cAuth = $parseClaude.Invoke($null, @('{"error":"CLAUDE_AUTH_REQUIRED"}'))
if ($cAuth.Ok -or $cAuth.Error -ne 'CLAUDE_AUTH_REQUIRED') { throw "CLAUDE_AUTH_FAIL" }
$results.Add("PASS [M1/6] ClaudeCodeLiveClient Parser: 5 boundary cases (normal 68%/82%, critical 12%, zero 0%, 7d-only 75%, auth-required)") | Out-Null

# === SUITE 2: GitHub Copilot Official User Quota JSON Parser (5 boundary cases) ===
$parseCopilot = $copilotClientType.GetMethod('ParseCopilotUserJson')
$pNormal = $parseCopilot.Invoke($null, @('{"quota_reset_date_utc":"2026-12-31T23:59:59Z","quota_snapshots":{"premium_interactions":{"unlimited":false,"percent_remaining":64.2},"chat":{"unlimited":false,"percent_remaining":91.0}}}'))
if (-not $pNormal.Ok -or $pNormal.Pools.Count -ne 2 -or $pNormal.Pools[0].RemainingPercent -ne 64 -or $pNormal.Pools[1].RemainingPercent -ne 91) { throw "COPILOT_NORMAL_FAIL" }

$pLow = $parseCopilot.Invoke($null, @('{"quota_reset_date":"2026-12-31","quota_snapshots":{"premium_interactions":{"unlimited":false,"percent_remaining":14.6},"chat":{"unlimited":true,"percent_remaining":100}}}'))
if (-not $pLow.Ok -or $pLow.Pools.Count -ne 1 -or $pLow.Pools[0].RemainingPercent -ne 15 -or $pLow.Pools[0].Status -ne 'critical') { throw "COPILOT_LOW_FAIL" }

$pUnlim = $parseCopilot.Invoke($null, @('{"quota_snapshots":{"premium_interactions":{"unlimited":true,"percent_remaining":100}}}'))
if (-not $pUnlim.Ok -or $pUnlim.Pools[0].RemainingPercent -ne 100 -or $pUnlim.Pools[0].Subtitle -ne 'Unlimited') { throw "COPILOT_UNLIM_FAIL" }

$pEmpty = $parseCopilot.Invoke($null, @('{"quota_snapshots":{}}'))
if ($pEmpty.Ok -or $pEmpty.Error -ne 'COPILOT_NO_QUOTA') { throw "COPILOT_EMPTY_FAIL" }

$pFree = $parseCopilot.Invoke($null, @('{"quota_reset_date_utc":"2027-01-01T00:00:00Z","quota_snapshots":{"chat":{"has_quota":true,"unlimited":false,"percent_remaining":100.0,"entitlement":200},"completions":{"has_quota":true,"unlimited":false,"percent_remaining":85.0,"entitlement":2000},"premium_interactions":{"has_quota":false,"unlimited":false,"percent_remaining":0.0,"entitlement":0}}}'))
if (-not $pFree.Ok -or $pFree.Pools.Count -ne 2 -or $pFree.Pools[0].Name -ne 'Copilot' -or $pFree.Pools[0].RemainingPercent -ne 100 -or $pFree.Pools[1].Name -ne 'Inline' -or $pFree.Pools[1].RemainingPercent -ne 85) { throw "COPILOT_FREE_SKU_FAIL" }

$pAuth = $parseCopilot.Invoke($null, @('{"error":"COPILOT_AUTH_REQUIRED"}'))
if ($pAuth.Ok -or $pAuth.Error -ne 'COPILOT_AUTH_REQUIRED') { throw "COPILOT_AUTH_FAIL" }
$results.Add("PASS [M2/6] CopilotLiveClient Parser: 6 boundary cases (Pro 64%+91%, critical 15%, unlimited, Free-SKU 100%+85%, empty, auth-required)") | Out-Null

# === SUITE 3: Zero-Install Mock Host Window Classification ===
$mockCfgType.GetField('MockHost').SetValue($null, [Enum]::Parse($hostEnum, 'ClaudeCode'))
$classifyMethod = $winType.GetMethod('ClassifyProcess', [Type[]]@([uint32], [string]))
$c1 = $classifyMethod.Invoke($null, @([uint32]0, 'Windows PowerShell [MOCK-HOST:ClaudeCode]'))
$c2 = $classifyMethod.Invoke($null, @([uint32]0, 'Visual Studio Code [MOCK-HOST:Copilot]'))
if ($c1.ToString() -ne 'ClaudeCode' -or $c2.ToString() -ne 'Copilot') { throw "MOCK_HOST_CLASSIFY_FAIL c1=$c1 c2=$c2" }
$mockCfgType.GetField('MockHost').SetValue($null, [Enum]::Parse($hostEnum, 'None'))
$results.Add("PASS [M3/6] Zero-Install Mock Host Classification: ClaudeCode & Copilot window routing verified") | Out-Null

# === SUITE 4: Per-Client Independent Layout & Offset Persistence ===
$wPref = [Activator]::CreateInstance($winType)
$setLayout = $winType.GetMethod('SetSavedLayoutState', $flags)
$isSavedVert = $winType.GetMethod('IsSavedVerticalLayout', $flags)
$setLayout.Invoke($wPref, @([Enum]::Parse($hostEnum, 'Copilot'), [Enum]::Parse($edgeEnum, 'Right'), $true)) | Out-Null
$setLayout.Invoke($wPref, @([Enum]::Parse($hostEnum, 'ClaudeCode'), [Enum]::Parse($edgeEnum, 'Top'), $false)) | Out-Null
if (-not $isSavedVert.Invoke($wPref, @([Enum]::Parse($hostEnum, 'Copilot')))) { throw "COPILOT_VERT_SAVE_FAIL" }
if ($isSavedVert.Invoke($wPref, @([Enum]::Parse($hostEnum, 'ClaudeCode')))) { throw "CLAUDE_HORIZ_SAVE_FAIL" }
$results.Add("PASS [M4/6] Per-Client Independent Layout State: Copilot=Vertical isolated from ClaudeCode=Horizontal") | Out-Null

# === SUITE 5: Bilingual Zero-CJK Audit for ClaudeCode & Copilot ===
function Get-AllTexts($dep) {
    $res = New-Object System.Collections.ArrayList
    if ($dep -is [System.Windows.Controls.TextBlock] -and $dep.Text) { $res.Add($dep.Text) | Out-Null }
    $cnt = [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($dep)
    for ($i=0; $i -lt $cnt; $i++) {
        foreach ($t in (Get-AllTexts ([System.Windows.Media.VisualTreeHelper]::GetChild($dep, $i)))) { $res.Add($t) | Out-Null }
    }
    return $res
}
$i18n.GetMethod('SetLanguageOverride').Invoke($null, @($false)) | Out-Null
foreach ($pair in @(
    @{ Host='ClaudeCode'; Field='_claudeSnapshot'; Snap=$cNormal; Expect='CLAUDE CODE QUOTA' },
    @{ Host='Copilot';    Field='_copilotSnapshot'; Snap=$pNormal; Expect='GITHUB COPILOT QUOTA' },
    @{ Host='ClaudeCode'; Field='_claudeSnapshot'; Snap=$cAuth;   Expect='Sign in to Claude Code' },
    @{ Host='Copilot';    Field='_copilotSnapshot'; Snap=$pAuth;   Expect='Sign in to GitHub Copilot' }
)) {
    $mockCfgType.GetField('MockHost').SetValue($null, [Enum]::Parse($hostEnum, $pair.Host))
    $w = [Activator]::CreateInstance($winType)
    $winType.GetField('_activeClient', $flags).SetValue($w, [Enum]::Parse($hostEnum, $pair.Host))
    $winType.GetField($pair.Field, $flags).SetValue($w, $pair.Snap)
    $winType.GetMethod('RenderPools', $flags).Invoke($w, @($true)) | Out-Null
    $winType.GetMethod('PopulateHoverCard', $flags).Invoke($w, $null) | Out-Null
    $allT = @(Get-AllTexts ($winType.GetField('_capsuleBorder', $flags).GetValue($w))) + @(Get-AllTexts ($winType.GetField('_hoverCardBorder', $flags).GetValue($w)))
    foreach ($t in $allT) {
        if ([string]$t -match '[\u4e00-\u9fff]') { throw "EN_CJK_LEAK_NEW_CLIENT ($($pair.Host)): $t" }
    }
    if (($allT -join ' | ') -notmatch [Regex]::Escape($pair.Expect)) { throw "MISSING_EXPECTED_EN_TEXT ($($pair.Expect))" }
}
$mockCfgType.GetField('MockHost').SetValue($null, [Enum]::Parse($hostEnum, 'None'))
$results.Add("PASS [M5/6] Bilingual Audit (Claude Code & Copilot): 0 CJK leaks across active/auth-error/hover states") | Out-Null

# === SUITE 6: Render 2x Retina Visual Inspection Sheet (Copilot + Claude Code across Skins & Micro Rings) ===
function Render-Elem($el) {
    $el.Measure((New-Object System.Windows.Size([Double]::PositiveInfinity,[Double]::PositiveInfinity)))
    $sz = $el.DesiredSize
    $el.Arrange((New-Object System.Windows.Rect(0,0,$sz.Width,$sz.Height)))
    $el.UpdateLayout()
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap([int][Math]::Ceiling($sz.Width*2), [int][Math]::Ceiling($sz.Height*2), 192, 192, [System.Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($el)
    return @{ Bmp=$rtb; W=$sz.Width; H=$sz.Height }
}
function Render-Client($isZh, $hostName, $field, $snap, $style, $density) {
    $i18n.GetMethod('SetLanguageOverride').Invoke($null, @($isZh)) | Out-Null
    $w = [Activator]::CreateInstance($winType)
    $winType.GetField('_activeClient', $flags).SetValue($w, [Enum]::Parse($hostEnum, $hostName))
    $winType.GetField('_isDarkTheme', $flags).SetValue($w, $true)
    $winType.GetField('_displayDensity', $flags).SetValue($w, [Enum]::Parse($densityEnum, $density))
    $winType.GetField('_prefs', $flags).GetValue($w).VisualStyle = $style
    $winType.GetField($field, $flags).SetValue($w, $snap)
    $winType.GetMethod('ApplyTheme', $flags).Invoke($w, $null) | Out-Null
    $winType.GetMethod('RenderPools', $flags).Invoke($w, @($true)) | Out-Null
    $winType.GetMethod('PopulateHoverCard', $flags).Invoke($w, $null) | Out-Null
    $cardEl = $winType.GetField('_hoverCardBorder', $flags).GetValue($w); $cardEl.Opacity = 1.0
    return @{
        Cap  = (Render-Elem ($winType.GetField('_capsuleBorder', $flags).GetValue($w)))
        Card = (Render-Elem $cardEl)
    }
}

$copGlass = Render-Client $true 'Copilot'    '_copilotSnapshot' $pNormal 'glass'    'Full'
$copTerm  = Render-Client $true 'Copilot'    '_copilotSnapshot' $pNormal 'terminal' 'Full'
$copMicro = Render-Client $true 'Copilot'    '_copilotSnapshot' $pNormal 'ghost'    'Micro'
$cldGhost = Render-Client $true 'ClaudeCode' '_claudeSnapshot'  $cLow    'ghost'    'Full'

$W = 600.0; $H = 340.0
$dv = New-Object System.Windows.Media.DrawingVisual
$dc = $dv.RenderOpen()
$dc.DrawRectangle((New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(13,14,18))), $null, (New-Object System.Windows.Rect(0,0,$W,$H)))
$dc.DrawImage($copGlass.Cap.Bmp, (New-Object System.Windows.Rect(24, 22, $copGlass.Cap.W, $copGlass.Cap.H)))
$dc.DrawImage($copTerm.Cap.Bmp,  (New-Object System.Windows.Rect(24, 68, $copTerm.Cap.W,  $copTerm.Cap.H)))
$dc.DrawImage($copMicro.Cap.Bmp, (New-Object System.Windows.Rect(380, 22, $copMicro.Cap.W, $copMicro.Cap.H)))
$dc.DrawImage($cldGhost.Cap.Bmp, (New-Object System.Windows.Rect(380, 68, $cldGhost.Cap.W, $cldGhost.Cap.H)))
$dc.DrawImage($copGlass.Card.Bmp,(New-Object System.Windows.Rect(24, 132, $copGlass.Card.W, $copGlass.Card.H)))
$dc.DrawImage($cldGhost.Card.Bmp,(New-Object System.Windows.Rect(310, 132, $cldGhost.Card.W, $cldGhost.Card.H)))
$dc.Close()

$outRtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap([int]($W*2), [int]($H*2), 192, 192, [System.Windows.Media.PixelFormats]::Pbgra32)
$outRtb.Render($dv)
$enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
$enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($outRtb))
$outPng = 'C:\Users\imgol\.gemini\antigravity\brain\a83cc207-d5f3-4cc4-87c7-e8e0a7efb8d6\scratch\phase2_mock_sandbox.png'
$fs = [System.IO.File]::Open($outPng, [System.IO.FileMode]::Create)
$enc.Save($fs); $fs.Close()
$results.Add("PASS [M6/6] Visual Inspection PNG Rendered: $outPng") | Out-Null

foreach ($r in $results) { Write-Output $r }
Write-Output "=== ALL 6 MOCK SANDBOX SUITES PASSED 100% ==="
