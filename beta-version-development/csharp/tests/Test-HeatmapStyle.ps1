param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[System.Reflection.Assembly]::LoadFrom($RhinoCommon) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/CALAGO/CALAGO.gha')) | Out-Null

function Assert($condition, $message) { if (!$condition) { throw $message } }
function Reject($action, $message) {
    $rejected = $false
    try { & $action | Out-Null } catch { $rejected = $true }
    Assert $rejected $message
}

$colors = [System.Drawing.Color[]]@([System.Drawing.Color]::Black, [System.Drawing.Color]::White)
$style = [Calago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $false)
Assert ($style.ColorAt(-10, 0, 100).R -eq 0) 'Below-range values must clamp to the low color.'
Assert ($style.ColorAt(110, 0, 100).R -eq 255) 'Above-range values must clamp to the high color.'
Assert ($style.ColorAt(50, 0, 100).R -eq 128) 'Midpoint must interpolate both colors.'
Assert ($style.ColorAt(7, 7, 7).R -eq 128) 'Constant data must use the middle color.'
Assert ($style.ColorAt(6, 7, 7).R -eq 0 -and $style.ColorAt(8, 7, 7).R -eq 255) 'A fixed constant range must still clamp outside values.'
$reverse = [Calago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $true)
Assert ($reverse.ColorAt(0, 0, 100).R -eq 255 -and $reverse.ColorAt(100, 0, 100).R -eq 0) 'Palette reversal must swap endpoint colors.'
$colors[0] = [System.Drawing.Color]::Red
Assert ($style.ColorAt(0, 0, 100).R -eq 0) 'Style must own a copy of its colors.'

$auto = [Calago.Core.Display.HeatmapStyle]::new($null, $null, $null, $false)
$domain = $auto.ResolveDomain([double[]]@(3, 7, 5))
Assert ($domain.Item1 -eq 3 -and $domain.Item2 -eq 7) 'Automatic range must reflect supplied visible-cell values.'
$constant = $auto.ResolveDomain([double[]]@(7, 7))
Assert ($constant.Item1 -eq 7 -and $constant.Item2 -eq 7) 'Constant range must not be inflated.'
Assert ($null -eq $auto.ResolveDomain([double[]]@())) 'Empty automatic data has no range.'
$fixedEmpty = $style.ResolveDomain([double[]]@())
Assert ($fixedEmpty.Item1 -eq 0 -and $fixedEmpty.Item2 -eq 100) 'Fixed range must survive empty data.'
$other = $style.ResolveDomain([double[]]@(25, 40))
Assert ($other.Item1 -eq 0 -and $other.Item2 -eq 100) 'Shared fixed styles must not auto-rescale each dataset.'
Assert ($style.ColorAt(0, -[double]::MaxValue, [double]::MaxValue).R -eq 128) 'Extreme finite range must not overflow normalization.'

Reject { [Calago.Core.Display.HeatmapStyle]::new(10, 0, $null, $false) } 'Reversed range must fail.'
Reject { [Calago.Core.Display.HeatmapStyle]::new([double]::NaN, 10, $null, $false) } 'Nonfinite limits must fail.'
Reject { [Calago.Core.Display.HeatmapStyle]::new(0, 10, [System.Drawing.Color[]]@([System.Drawing.Color]::Red), $false) } 'One-color palettes must fail.'
Reject { $auto.ResolveDomain([double[]]@([double]::NaN)) } 'Nonfinite data must fail.'
$partial = [Calago.Core.Display.HeatmapStyle]::new(20, $null, $null, $false)
Reject { $partial.ResolveDomain([double[]]@(1, 5)) } 'A partial limit above the automatic maximum must fail.'
Write-Output 'Heatmap style regressions passed: custom colors, interpolation, clamping, reversal, constant/empty/fixed/automatic ranges, copy ownership, extreme values, and invalid inputs.'

$names = [Calago.Core.Display.HeatmapPalettes]::Names
Assert ($names.Count -eq 6) 'Expected six built-in palettes.'
foreach ($name in $names) {
    $palette = [Calago.Core.Display.HeatmapPalettes]::GetColors($name)
    $preset = [Calago.Core.Display.HeatmapStyle]::new(0, 1, $palette, $false)
    $flipped = [Calago.Core.Display.HeatmapStyle]::new(0, 1, $palette, $true)
    Assert ($preset.ColorAt(0, 0, 1).ToArgb() -eq $palette[0].ToArgb()) "Low endpoint mismatch: $name"
    Assert ($preset.ColorAt(1, 0, 1).ToArgb() -eq $palette[$palette.Count - 1].ToArgb()) "High endpoint mismatch: $name"
    Assert ($flipped.ColorAt(0, 0, 1).ToArgb() -eq $palette[$palette.Count - 1].ToArgb()) "Reversal mismatch: $name"
    Assert ($palette[0].ToArgb() -ne $palette[$palette.Count - 1].ToArgb()) "Endpoints must differ: $name"
}
$defaultColors = [Calago.Core.Display.HeatmapPalettes]::GetColors([Calago.Core.Display.HeatmapPalettes]::DefaultName)
Assert ($auto.Colors[0].ToArgb() -eq $defaultColors[0].ToArgb()) 'Default style must use the shared palette catalog.'
Assert ($defaultColors[0].R -eq 40 -and $defaultColors[0].G -eq 90 -and $defaultColors[0].B -eq 200 -and $defaultColors[0].A -eq 219) 'Existing default appearance must be preserved.'
Reject { [Calago.Core.Display.HeatmapPalettes]::GetColors('missing') } 'Unknown presets must not silently change palettes.'
Write-Output 'All six palette presets passed: endpoints, reversal, distinct colors, legacy default and unknown-name rejection.'
