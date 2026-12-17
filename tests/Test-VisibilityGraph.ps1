param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$component = [Galago.Grasshopper.Components.VisibilityGraphComponent]::new()
$quick = [Galago.Grasshopper.Components.QuickVisibilityGraphComponent]::new()
if (($component.Params.Input.Name -join '|') -ne 'Scene|Directed|View Depth|Intersection Tolerance|Run' -or
    ($quick.Params.Input.Name -join '|') -ne 'Boundary|Grid Spacing|Eye Offset Z|Obstacles|View Depth|Options|Run|Path' -or
    ($quick.Params.Output.Name -join '|') -ne 'Results|Folder') { throw 'Graph port contract' }

$view = [Galago.Core.Fov.Fov2D]::new(1.0,1.1,[Rhino.Geometry.Vector3d]::XAxis)
$sample = [Galago.Core.Fov.FovSampler]::Sample($view,0.2)
$observers = [object[]]@(
    foreach ($i in 0..2) {
        [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new($i,0,0),0,$sample,"node_$i")
    }
)
$scene = [Galago.Core.Environment.GalagoEnvironment]::new($observers)
$solver = [Galago.Core.Solvers.VisibilityGraphSolver]
$results = $solver::Solve($scene,$false,1.1,0.001)
$chain = $results.Graph
if (@($chain.Edges()).Count -ne 2 -or ($chain.Measure('connectivity') -join ',') -ne '1,2,1' -or
    $chain.Measure('mean_depth')[0] -ne 1.5 -or $chain.Measure('visual_integration')[1] -ne 1 -or
    $chain.Measure('visual_control')[1] -ne 2 -or $chain.Measure('clustering_coefficient')[1] -ne 0) { throw 'Undirected chain' }

$triangle = $solver::Solve($scene,$false,$null,0.001).Graph
if (@($triangle.Edges()).Count -ne 3 -or $triangle.Measure('clustering_coefficient')[0] -ne 1) {throw 'Complete triangle'}
$directed = $solver::Solve($scene,$true,$null,0.001).Graph
if (($directed.Measure('connectivity') -join ',') -ne '1,1,0' -or $directed.Measure('mean_depth')[0] -ne 1.5 -or
    $null -ne $directed.Measure('mean_depth')[1]) {throw 'Directed FOV or unreachable depth'}
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$build = $solver.GetMethod('Build',$flags)
$eyes = [Rhino.Geometry.Point3d[]]@($observers.Eye)
$views = [Galago.Core.Fov.IFov[]]@($observers.Fov)
$occlusion = [Func[Rhino.Geometry.Point3d,Rhino.Geometry.Point3d,bool]]{param($a,$b) return $a.X -lt 1}
$blocked = $build.Invoke($null,@($eyes,$views,$false,1.1,0.001,$occlusion))
if (($blocked.Measure('connectivity') -join ',') -ne '0,1,1') {throw 'Blocked pair'}
$metric = [Galago.Core.Metrics.GridMetricData]::new($results,'connectivity',$null)
if (($metric.ObserverIds -join ',') -ne 'node_0,node_1,node_2' -or ($metric.Values -join ',') -ne '1,2,1') {throw 'Graph metrics alignment'}
'Visibility Graph passed: ports, open and blocked pairs, directed FOV, depth, clustering, control, integration and metric data.'
