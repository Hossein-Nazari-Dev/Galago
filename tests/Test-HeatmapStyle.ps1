param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[System.Reflection.Assembly]::LoadFrom($RhinoCommon) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')) | Out-Null

function Assert($condition, $message) { if (!$condition) { throw $message } }
function Reject($action, $message) {
    $rejected = $false
    try { & $action | Out-Null } catch { $rejected = $true }
    Assert $rejected $message
}

$colors = [System.Drawing.Color[]]@([System.Drawing.Color]::Black, [System.Drawing.Color]::White)
$style = [Galago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $false)
Assert ($style.ColorAt(-10, 0, 100).R -eq 0) 'Below-range values must clamp to the low color.'
Assert ($style.ColorAt(110, 0, 100).R -eq 255) 'Above-range values must clamp to the high color.'
Assert ($style.ColorAt(50, 0, 100).R -eq 128) 'Midpoint must interpolate both colors.'
Assert ($style.ColorAt(7, 7, 7).R -eq 128) 'Constant data must use the middle color.'
Assert ($style.ColorAt(6, 7, 7).R -eq 0 -and $style.ColorAt(8, 7, 7).R -eq 255) 'A fixed constant range must still clamp outside values.'
$reverse = [Galago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $true)
Assert ($reverse.ColorAt(0, 0, 100).R -eq 255 -and $reverse.ColorAt(100, 0, 100).R -eq 0) 'Palette reversal must swap endpoint colors.'
$colors[0] = [System.Drawing.Color]::Red
Assert ($style.ColorAt(0, 0, 100).R -eq 0) 'Style must own a copy of its colors.'

$auto = [Galago.Core.Display.HeatmapStyle]::new($null, $null, $null, $false)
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

Reject { [Galago.Core.Display.HeatmapStyle]::new(10, 0, $null, $false) } 'Reversed range must fail.'
Reject { [Galago.Core.Display.HeatmapStyle]::new([double]::NaN, 10, $null, $false) } 'Nonfinite limits must fail.'
Reject { [Galago.Core.Display.HeatmapStyle]::new(0, 10, [System.Drawing.Color[]]@([System.Drawing.Color]::Red), $false) } 'One-color palettes must fail.'
Reject { $auto.ResolveDomain([double[]]@([double]::NaN)) } 'Nonfinite data must fail.'
$partial = [Galago.Core.Display.HeatmapStyle]::new(20, $null, $null, $false)
$partialDomain = $partial.ResolveDomain([double[]]@(1, 5))
Assert ($partialDomain.Item1 -eq 20 -and $partialDomain.Item2 -eq 20) 'Partial minimum above the data must still clamp.'
$capped = [Galago.Core.Display.HeatmapStyle]::new($null, 10, $colors, $false, 11, $null, $null, 3, 4)
$capDomain = $capped.ResolveDomain([double[]]@(10, 12, 14))
Assert ($capDomain.Item1 -eq 10 -and $capDomain.Item2 -eq 10) 'A cap below the data must still clamp.'
Assert ($capped.ColorAt(10, 10, 10).ToArgb() -eq $capped.Colors[1].ToArgb()) 'A value at the cap must have the last color.'
Assert (($capped.GetLegendValues(0, 10) -join ',') -eq '0,3,6,9,10') 'Legend must include both endpoints.'
Assert (($capped.GetLegendValues(0, 2) -join ',') -eq '0,2') 'Step above the range must retain its endpoints.'
Assert ([Galago.Core.Display.HeatmapStyle]::FormatLabel(-1.268e-15, 4) -ceq '0') 'Near-zero labels must not use scientific notation or signed zero.'
Assert ([Galago.Core.Display.HeatmapStyle]::FormatLabel(0.162935, 4) -ceq '0.1629') 'Labels must respect decimal precision.'
Assert ($capped.GetLegendValues(0, 1000).Count -eq 335) 'User spacing must support more than 128 labels.'
Reject { $capped.GetLegendValues(0, 1e15) } 'Step must fit the viewport mesh capacity.'
$legend = [Galago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $false, 6, $null, 2.5)
if ($auto.LegendSteps -ne 11 -or $legend.LegendSteps -ne 6 -or $legend.LegendSwatchSize -ne 2.5) {
    throw 'Legend settings were not retained'
}
Reject { [Galago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $false, 1, $null, $null) } 'Too few legend steps must fail.'
Reject { [Galago.Core.Display.HeatmapStyle]::new(0, 100, $colors, $false, 6, $null, -1) } 'Negative legend size must fail.'
Write-Output 'Heatmap style regressions passed: colors, ranges and legend settings.'

$names = [Galago.Core.Display.HeatmapPalettes]::Names
Assert ($names.Count -eq 6) 'Expected six built-in palettes.'
foreach ($name in $names) {
    $palette = [Galago.Core.Display.HeatmapPalettes]::GetColors($name)
    $preset = [Galago.Core.Display.HeatmapStyle]::new(0, 1, $palette, $false)
    $flipped = [Galago.Core.Display.HeatmapStyle]::new(0, 1, $palette, $true)
    Assert ($preset.ColorAt(0, 0, 1).ToArgb() -eq $palette[0].ToArgb()) "Low endpoint mismatch: $name"
    Assert ($preset.ColorAt(1, 0, 1).ToArgb() -eq $palette[$palette.Count - 1].ToArgb()) "High endpoint mismatch: $name"
    Assert ($flipped.ColorAt(0, 0, 1).ToArgb() -eq $palette[$palette.Count - 1].ToArgb()) "Reversal mismatch: $name"
    Assert ($palette[0].ToArgb() -ne $palette[$palette.Count - 1].ToArgb()) "Endpoints must differ: $name"
}
$defaultColors = [Galago.Core.Display.HeatmapPalettes]::GetColors([Galago.Core.Display.HeatmapPalettes]::DefaultName)
Assert ($auto.Colors[0].ToArgb() -eq $defaultColors[0].ToArgb()) 'Default style must use the shared palette catalog.'
Assert ($defaultColors[0].R -eq 40 -and $defaultColors[0].G -eq 90 -and $defaultColors[0].B -eq 200 -and $defaultColors[0].A -eq 219) 'Existing default appearance must be preserved.'
Reject { [Galago.Core.Display.HeatmapPalettes]::GetColors('missing') } 'Unknown presets must not silently change palettes.'
Write-Output 'All six palette presets passed: endpoints, reversal, distinct colors, default palette and unknown-name rejection.'
