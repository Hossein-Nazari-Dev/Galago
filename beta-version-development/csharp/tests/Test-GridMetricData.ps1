param(
    [string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll'
)
$ErrorActionPreference = 'Stop'
[System.Reflection.Assembly]::LoadFrom($RhinoCommon) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/CALAGO/CALAGO.gha')) | Out-Null

function Assert($condition, $message) {
    if (!$condition) { throw $message }
}

$results = [System.Collections.Generic.List[Calago.Core.Results.IsovistResult]]::new()
foreach ($entry in @(@('valid', 12.0), @('missing', $null), @('nonfinite', [double]::NaN))) {
    $observer = [Calago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(0,0,0), 0, $null, $entry[0], $null)
    $rays = [System.Collections.Generic.List[Calago.Core.Results.RayResult]]::new()
    if ($null -ne $entry[1]) {
        $ray = [Calago.Core.Results.RayResult]::new()
        $ray.Distance = $entry[1]
        $rays.Add($ray)
    }
    $results.Add([Calago.Core.Results.IsovistResult]::new($observer, $null, $null, $rays, 'valid_1d', $null))
}
$set = [Calago.Core.Results.IsovistResultSet]::new($results, 'valid', $null)
$data = [Calago.Core.Metrics.GridMetricData]::new($set, 'mean_distance', $null)
Assert ($data.Rows.Count -eq 3) 'Missing rows must not shift observer alignment.'
Assert ($data.Values[0] -eq 12 -and $null -eq $data.Values[1] -and $null -eq $data.Values[2]) 'Expected finite, null, null values.'
Assert (($data.ObserverIds -join ',') -eq 'valid,missing,nonfinite') 'Observer order changed.'
Assert (($data.MissingObserverIds -join ',') -eq 'missing,nonfinite') 'Missing observer diagnostics are incorrect.'
Assert ($data.ValueByObserverId.Count -eq 1 -and $data.ValueByObserverId['valid'] -eq 12) 'Only finite values may enter the heatmap lookup.'
$area = [Calago.Core.Metrics.GridMetricData]::new($set, 'area', $null)
Assert ($area.Rows.Count -eq 3 -and $area.ValueByObserverId.Count -eq 0) 'All missing areas must produce usable empty metric data.'
$counts = [Calago.Core.Metrics.GridMetricData]::new($set, 'hit_count', $null)
Assert ($counts.ValueByObserverId.Count -eq 3 -and $counts.Values[1] -eq 0) 'Real zero values must remain valid.'
$excludedSet = [Calago.Core.Results.IsovistResultSet]::new($results, 'valid', $null, [string[]]@('obstacle_observer'))
$excludedData = [Calago.Core.Metrics.GridMetricData]::new($excludedSet, 'mean_distance', $null)
Assert ($excludedData.ExcludedObserverIds.Contains('obstacle_observer')) 'Solver exclusion metadata must reach the heatmap.'
Assert (!$excludedData.ExcludedObserverIds.Contains('missing')) 'Unavailable metrics must not become exclusions.'
Assert ($excludedData.Rows.Count -eq 3 -and $excludedData.MissingObserverIds.Count -eq 2) 'Exclusions must not change valid rows or suppress real missing metrics.'
foreach ($name in @('unknown_metric', 'hit_counts_by_obstacle_type')) {
    $rejected = $false
    try { [Calago.Core.Metrics.GridMetricData]::new($set, $name, $null) | Out-Null }
    catch { $rejected = $true }
    Assert $rejected "Invalid metric must still be rejected: $name"
}
Write-Output 'Grid metric regressions passed: mixed data, alignment, diagnostics, all missing, zero, and invalid names/types.'
