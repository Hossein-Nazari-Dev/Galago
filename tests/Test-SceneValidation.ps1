param([string]$RhinoCommon = 'C:/Program Files/Rhino 8/System/netcore/RhinoCommon.dll')
$ErrorActionPreference = 'Stop'
[Reflection.Assembly]::LoadFrom($RhinoCommon) > $null
[Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha')) > $null
$check = [Galago.Core.Environment.GalagoEnvironment].GetMethod('ValidateEyes',[Reflection.BindingFlags]'Static,NonPublic')
$base = [Rhino.Geometry.Point3d]::Origin
$low = [Galago.Core.Observers.PointObserver]::new($base,0,$null,'low')
$high = [Galago.Core.Observers.PointObserver]::new($base,2,$null,'high')
$points = [Galago.Core.Observers.IObserver[]]@($low,$high)
$grid = [Collections.Generic.HashSet[Galago.Core.Observers.IObserver]]::new()
$excluded = [Collections.Generic.Dictionary[string,Galago.Core.Environment.ExclusionReason]]::new()
$blocked = [Func[Rhino.Geometry.Point3d,double]]{param($eye) [double]$eye.Z }
$warnings = [Collections.Generic.List[string]]::new()
$arguments = [object[]]@($points,$grid,$excluded,'box',0.0,$blocked,$warnings)
$failed = $false
try { $check.Invoke($null,$arguments) }
catch { $failed = $_.Exception.InnerException.Message -like '*low*box*' }
if (!$failed -or $excluded.Count) { throw 'Standalone point must stop validation and identify the obstacle.' }
$grid.UnionWith($points)
$check.Invoke($null,$arguments)
if ($excluded.Count -ne 1 -or !$excluded.ContainsKey('low')) { throw 'Only the low eye should be excluded.' }
$arguments[5] = [Func[Rhino.Geometry.Point3d,double]]{param($eye) 0.0}
$check.Invoke($null,$arguments)
if ($excluded.Count -ne 2) { throw 'Fully blocked grid should keep both excluded IDs.' }
$scene = [Galago.Core.Environment.GalagoEnvironment]::new([object[]]@($low,$high),$null,$null)
if ($scene.ExcludedObserverIds.Count -or $scene.Observers.Count -ne 2) { throw 'Exclusions leaked to another scene.' }
'Scene validation passed with synthetic containment predicates.'
$excluded.Clear()
$grid.Clear()
$arguments[4] = 0.25
$arguments[5] = [Func[Rhino.Geometry.Point3d,double]]{param($eye) if ($eye.Z -eq 0) {0.24} else {0.25}}
$check.Invoke($null,$arguments)
if ($warnings.Count -ne 1 -or $warnings[0] -notlike '*low*retained*box*0.24*0.25*' -or $excluded.Count) {
    throw 'Standalone point must stay in the scene and warn with IDs and distances'
}
$warnings.Clear()
$grid.Add($low) > $null
# Mixed scene: low grid eye is excluded, high standalone eye at the threshold stays valid.
$check.Invoke($null,$arguments)
if ($warnings.Count -or $excluded.Count -ne 1 -or $excluded['low'] -ne 'ObstacleClearance') {throw 'Mixed scene clearance failed'}
$excluded.Clear()
$grid.UnionWith($points)
$check.Invoke($null,$arguments)
if ($warnings.Count -or $excluded.Count -ne 1 -or $excluded['low'] -ne 'ObstacleClearance') {throw 'Strict obstacle clearance failed'}
$boundary = [Galago.Core.Environment.GalagoEnvironment].GetMethod('ValidateBoundary',[Reflection.BindingFlags]'Static,NonPublic')
$edge = [Func[Rhino.Geometry.Point3d,double]]{param($eye) 0.10}
$boundary.Invoke($null,@($points,$excluded,0.1,$edge))
if ($excluded.Count -ne 1) {throw 'Equality must keep the eye'}
$boundary.Invoke($null,@($points,$excluded,0.11,$edge))
if ($excluded['high'] -ne 'BoundaryClearance' -or $excluded['low'] -ne 'ObstacleClearance') {throw 'Independent boundary filtering failed'}
foreach ($invalid in @(-1.0,[double]::NaN,[double]::PositiveInfinity)) {
    foreach ($side in 0,1) {
        $rejected = $false
        try {
            if ($side) { [Galago.Core.Environment.SceneOptions]::new(0,$invalid) > $null }
            else { [Galago.Core.Environment.SceneOptions]::new($invalid,0) > $null }
        } catch { $rejected = $_.Exception.InnerException -is [ArgumentException] }
        if (!$rejected) {throw 'Invalid clearance accepted'}
    }
}
'Grid clearance thresholds, standalone eyes, exclusion reasons and invalid values passed.'

# Type validation must reject curves before calling native geometry validation.
$curve = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Rhino.Geometry.LineCurve])
$supportsGeometry = [Galago.Core.Obstacles.Obstacle].GetMethod('SupportsGeometry',[Reflection.BindingFlags]'Static,NonPublic')
foreach ($type in [Rhino.Geometry.Brep],[Rhino.Geometry.Mesh],[Rhino.Geometry.PlaneSurface],[Rhino.Geometry.Extrusion]) {
    $geometry = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)
    if (!$supportsGeometry.Invoke($null,@($geometry))) { throw "Supported obstacle type rejected: $type" }
}
foreach ($type in [Galago.Core.Obstacles.BuildingObstacle],[Galago.Core.Obstacles.TreeObstacle]) {
    $rejected = $false
    try { $null = $type::new($curve,'curve') }
    catch {
        $rejected = $_.Exception.InnerException -is [ArgumentException] -and
            $_.Exception.InnerException.Message -like '*Unsupported obstacle geometry (LineCurve)*'
    }
    if (!$rejected) { throw "$type must reject curves with an actionable diagnostic" }
}
'Obstacle geometry types passed.'
