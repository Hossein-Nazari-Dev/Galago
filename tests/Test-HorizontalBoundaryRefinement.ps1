param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[Reflection.Assembly]::LoadFrom($RhinoCommon) > $null
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$options = [Galago.Core.Solvers.SolverOptions]::Default
$method = $a.GetType('Galago.Core.Solvers.HorizontalBoundaryRefiner').GetMethod(
    'Refine', [Reflection.BindingFlags]'Static,NonPublic')

function CheckRefinement($fov, $spacing, $trace, $settings = $options) {
    $base = [Galago.Core.Fov.FovSampler]::Sample($fov, $spacing)
    $original = [Galago.Core.Results.RayResult[]]@($base.Directions | ForEach-Object { $trace.Invoke($_) })
    $refined = @($method.Invoke($null, @($fov, $original, $settings, $trace)))
    return @{ Original = $original; Refined = $refined }
}

$arc = [Galago.Core.Fov.Fov2D]::new([Math]::PI / 2, 10, [Rhino.Geometry.Vector3d]::XAxis)

$flat = [Func[Rhino.Geometry.Vector3d,Galago.Core.Results.RayResult]]{
    param($direction)
    $distance = 5 / $direction.X
    return [Galago.Core.Results.RayResult]@{
        EndPoint = [Rhino.Geometry.Point3d]::new(5, $direction.Y * $distance, 0)
        Distance = $distance
        Hit = $true
        ObstacleId = 'wall'
    }
}
$unchanged = CheckRefinement $arc ([Math]::PI / 4) $flat
if ($unchanged.Refined.Count -ne $unchanged.Original.Count) { throw 'A straight wall requires no added samples.' }

$curved = [Func[Rhino.Geometry.Vector3d,Galago.Core.Results.RayResult]]{
    param($direction)
    return [Galago.Core.Results.RayResult]@{
        EndPoint = [Rhino.Geometry.Point3d]::new(5 * $direction.X, 5 * $direction.Y, 0)
        Distance = 5
        Hit = $true
        ObstacleId = 'curve'
    }
}
$bent = CheckRefinement $arc ([Math]::PI / 4) $curved
if ($bent.Refined.Count -le $bent.Original.Count) { throw 'A curved boundary needs local refinement.' }
if (@($bent.Refined | Where-Object IsRefinement).Count -ne ($bent.Refined.Count - $bent.Original.Count)) {
    throw "Only retained midpoint rays should be marked as refined."
}
$looseChord = [Galago.Core.Solvers.SolverOptions]::new(0.001, $true, 1, [Math]::PI / 180)
$loose = CheckRefinement $arc ([Math]::PI / 4) $curved $looseChord
if ($loose.Refined.Count -ne $loose.Original.Count) { throw 'Chord Error must control acceptance independently of intersection tolerance.' }

$transition = [Func[Rhino.Geometry.Vector3d,Galago.Core.Results.RayResult]]{
    param($direction)
    $hit = $direction.Y -ge 0
    $distance = if ($hit) { 5 } else { 10 }
    return [Galago.Core.Results.RayResult]@{
        EndPoint = [Rhino.Geometry.Point3d]::new($distance * $direction.X, $distance * $direction.Y, 0)
        Distance = $distance
        Hit = $hit
    }
}
$edge = CheckRefinement $arc ([Math]::PI / 4) $transition
$coarseAngle = [Galago.Core.Solvers.SolverOptions]::new(0.001, $true, 0.001, [Math]::PI / 18)
$coarseEdge = CheckRefinement $arc ([Math]::PI / 4) $transition $coarseAngle
if ($coarseEdge.Refined.Count -ge $edge.Refined.Count) { throw 'Angular Threshold must control subdivision depth.' }
for ($i = 1; $i -lt $edge.Refined.Count; $i++) {
    $first = $edge.Refined[$i - 1]
    $second = $edge.Refined[$i]
    if ($first.Hit -eq $second.Hit) { continue }
    $gap = [Math]::Atan2($second.EndPoint.Y, $second.EndPoint.X) -
        [Math]::Atan2($first.EndPoint.Y, $first.EndPoint.X)
    if ($gap -le 0 -or $gap -gt [Math]::PI / 180 + 1e-12) {
        throw 'A hit/miss transition must be localized within one degree.'
    }
}

$full = [Galago.Core.Fov.Fov2D]::new([Math]::Tau, 10, [Rhino.Geometry.Vector3d]::XAxis)
$seam = CheckRefinement $full ([Math]::PI / 2) $transition
$end = $seam.Refined[-1].EndPoint
if ($end.Y -ge 0 -or -[Math]::Atan2($end.Y, $end.X) -gt [Math]::PI / 180 + 1e-12) {
    throw 'The closing hit/miss interval must also be refined.'
}

'Boundary refinement regressions passed: straight walls, curves, hit transitions and the full-turn seam.'

