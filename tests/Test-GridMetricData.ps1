param(
    [string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll'
)
$ErrorActionPreference = 'Stop'
[System.Reflection.Assembly]::LoadFrom($RhinoCommon) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')) | Out-Null

function Assert($condition, $message) {
    if (!$condition) { throw $message }
}

$results = [System.Collections.Generic.List[Galago.Core.Results.IsovistResult]]::new()
foreach ($entry in @(@('valid', 12.0), @('missing', $null), @('nonfinite', [double]::NaN))) {
    $observer = [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(0,0,0), 0, $null, $entry[0], $null)
    $rays = [System.Collections.Generic.List[Galago.Core.Results.RayResult]]::new()
    if ($null -ne $entry[1]) {
        $ray = [Galago.Core.Results.RayResult]::new()
        $ray.Distance = $entry[1]
        $rays.Add($ray)
    }
    $results.Add([Galago.Core.Results.IsovistResult]::new($observer, $null, $null, $rays, 'valid_1d', $null))
}
$set = [Galago.Core.Results.IsovistResultSet]::new($results, 'valid', $null)
$data = [Galago.Core.Metrics.GridMetricData]::new($set, 'mean_distance', $null)
Assert ($data.Rows.Count -eq 3) 'Missing rows must not shift observer alignment.'
Assert ($data.Values[0] -eq 12 -and $null -eq $data.Values[1] -and $null -eq $data.Values[2]) 'Expected finite, null, null values.'
Assert (($data.ObserverIds -join ',') -eq 'valid,missing,nonfinite') 'Observer order changed.'
Assert (($data.MissingObserverIds -join ',') -eq 'missing,nonfinite') 'Missing observer diagnostics are incorrect.'
Assert ($data.ValueByObserverId.Count -eq 1 -and $data.ValueByObserverId['valid'] -eq 12) 'Only finite values may enter the heatmap lookup.'
$area = [Galago.Core.Metrics.GridMetricData]::new($set, 'area', $null)
Assert ($area.Rows.Count -eq 3 -and $area.ValueByObserverId.Count -eq 0) 'All missing areas must produce usable empty metric data.'
$counts = [Galago.Core.Metrics.GridMetricData]::new($set, 'hit_count', $null)
Assert ($counts.ValueByObserverId.Count -eq 3 -and $counts.Values[1] -eq 0) 'Real zero values must remain valid.'
$excludedSet = [Galago.Core.Results.IsovistResultSet]::new($results, 'valid', $null, [string[]]@('obstacle_observer'))
$excludedData = [Galago.Core.Metrics.GridMetricData]::new($excludedSet, 'mean_distance', $null)
Assert ($excludedData.ExcludedObserverIds.Contains('obstacle_observer')) 'Solver exclusion metadata must reach the heatmap.'
Assert (!$excludedData.ExcludedObserverIds.Contains('missing')) 'Unavailable metrics must not become exclusions.'
Assert ($excludedData.Rows.Count -eq 3 -and $excludedData.MissingObserverIds.Count -eq 2) 'Exclusions must not change valid rows or suppress real missing metrics.'
foreach ($name in @('unknown_metric', 'hit_counts_by_obstacle_type')) {
    $rejected = $false
    try { [Galago.Core.Metrics.GridMetricData]::new($set, $name, $null) | Out-Null }
    catch { $rejected = $true }
    Assert $rejected "Invalid metric must still be rejected: $name"
}
$results[0].Volume = 42.5
$volume = [Galago.Core.Metrics.GridMetricData]::new($set, 'volume', $null)
Assert ($volume.Values[0] -eq 42.5 -and $null -eq $volume.Values[1]) 'Volume must preserve missing rows.'
$rejected = $false
try { [Galago.Core.Environment.GalagoEnvironment]::new([object[]]@($observer,$observer),$null,$null) | Out-Null }
catch { $rejected = $_.Exception.InnerException.Message -like '*Duplicate Observer ID*' }
Assert $rejected 'Duplicate observer IDs must be rejected before solving.'
$countsMethod = [Galago.Core.Observers.GridObserver].GetMethod('CellCounts',[Reflection.BindingFlags]'Static,NonPublic')
$shape = $countsMethod.Invoke($null,@(10.0,5.0,2.0))
Assert ($shape.Item1 -eq 5 -and $shape.Item2 -eq 2) 'Normal spacing must preserve grid dimensions.'
foreach ($spacing in @(1e-300,0.00001)) {
    $rejected = $false
    try { $countsMethod.Invoke($null,@(10.0,5.0,$spacing)) | Out-Null }
    catch { $rejected = $_.Exception.InnerException -is [ArgumentException] }
    Assert $rejected 'Excessive grids must fail before integer conversion or allocation.'
}
Write-Output 'Grid metric regressions passed: mixed data, alignment, diagnostics, all missing, zero, and invalid names/types.'
