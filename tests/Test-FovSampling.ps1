param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[Reflection.Assembly]::LoadFrom($RhinoCommon) > $null
[Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')) > $null

$heading = [Rhino.Geometry.Vector3d]::XAxis
$horizontal = [Galago.Core.Fov.Fov2D]::new([Math]::PI / 2, 10, $heading)
$samples = [Galago.Core.Fov.FovSampler]::Sample($horizontal, ([Math]::PI / 6))
if ($samples.Directions.Count -ne 4 -or ![object]::ReferenceEquals($samples.Fov, $horizontal)) {
    throw 'A ninety-degree aperture with thirty-degree spacing must share its FOV and include four directions.'
}
$first = $samples.Directions[0]
$last = $samples.Directions[3]
if ([Math]::Abs($first.Y + [Math]::Sqrt(0.5)) -gt 1e-12 -or
    [Math]::Abs($last.Y - [Math]::Sqrt(0.5)) -gt 1e-12) {
    throw 'The sampled arc must include its two ends.'
}

$full = [Galago.Core.Fov.Fov2D]::new([Math]::Tau, 10, $heading)
$fullSamples = [Galago.Core.Fov.FovSampler]::Sample($full, ([Math]::PI / 36))
if ($fullSamples.Directions.Count -ne 72 -or $fullSamples.Directions[-1] -eq $fullSamples.Directions[0]) {
    throw 'A full turn must produce seventy-two unique samples without repeating the seam.'
}

$rejected = $false
try {
    [Galago.Core.Fov.FovSampler]::Sample($full, 1e-12) > $null
} catch {
    $rejected = $_.Exception.InnerException -is [ArgumentException]
}
if (!$rejected) { throw 'Excessive sampling must be rejected before allocating the directions.' }

'FOV sampling regressions passed: limits, full turn, shared FOV and oversized sampling.'
