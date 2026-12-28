param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$sample = $a.GetType('Galago.Core.Obstacles.PreparedObstacle').GetMethod('PassageSample',$flags)
$forward = [Rhino.Geometry.Vector3d]::XAxis
$reverse = [Rhino.Geometry.Vector3d]::new(-1,0,0)
$samples = foreach ($i in 0..1999) {
    $start = [Rhino.Geometry.Point3d]::new(0,$i/100.0,1.5)
    $end = [Rhino.Geometry.Point3d]::new(15,$i/100.0,1.5)
    $value = $sample.Invoke($null,@([ulong]120,$start,$forward))
    if ($value -ne $sample.Invoke($null,@([ulong]120,$end,$reverse))) { throw 'Sight line changed with endpoint order' }
    $value
}
$fraction = @($samples | Where-Object { $_ -lt 0.6 }).Count / $samples.Count
if ([Math]::Abs($fraction - 0.6) -gt 0.04) { throw "Unexpected passage fraction $fraction" }

$at = [Rhino.Geometry.Point3d]::Origin
$view = [Galago.Core.Fov.Fov2D]::new(1.0,10,$forward)
$eye = [Galago.Core.Observers.PointObserver]::new($at,0,$null,'optical')
$rayType = [Galago.Core.Results.RayResult]
$rays = [Galago.Core.Results.RayResult[]]@(
    [Galago.Core.Results.RayResult]@{Hit=$true;ObstacleType='tree'}
    [Galago.Core.Results.RayResult]@{Hit=$true;ObstacleType='building'}
    [Galago.Core.Results.RayResult]@{Hit=$false}
    [Galago.Core.Results.RayResult]@{Hit=$true;ObstacleType='tree'}
)
$rayType.GetProperty('IsRefinement').SetValue($rays[3],$true)
$result = [Galago.Core.Results.IsovistResult]::new($eye,$view,$null,$rays,'valid_2d',$null)
$metrics = [Galago.Core.Metrics.IsovistMetrics]::new($result)
if ($metrics.TreeBlockageRatio -ne 1/3 -or $metrics.BuildingBlockageRatio -ne 1/3 -or $metrics.TreeHitCount -ne 2) {
    throw 'Blockage ratios must exclude refinement rays and include misses'
}

$assembly = [Galago.Grasshopper.Components.BuildingAssemblyComponent]::new()
$tree = [Galago.Grasshopper.Components.TreeObstacleComponent]::new()
$preview = [Galago.Grasshopper.Components.PreviewSceneComponent]::new()
if (($assembly.Params.Input.Name -join '|') -ne 'Opaque Geometry|Transparent Geometry|Obstacle ID' -or
    ($tree.Params.Input.Name -join '|') -ne 'Geometry|Porosity|Obstacle ID' -or
    !$tree.Params.Input[1].Optional -or $tree.Params.Input[1].PersistentData.AllData($true).Value -ne 0 -or
    $preview.Params.Input[0].Name -ne 'Scene' -or !$preview.IsPreviewCapable) { throw 'Optical component ports' }
$preview.CreateAttributes()
$preview.Attributes.PerformLayout()

Add-Type -TypeDefinition @"
public class OpticalGeometryAccess : System.Reflection.DispatchProxy
{
    public object Results;
    public object Filter;
    public object MetricOutput;
    public object Geometry;
    public bool ReadMetrics;
    public readonly System.Collections.Generic.Dictionary<int, object> Trees = new();
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        int i = (int)arguments[0];
        if (method.Name == "GetDataList" && i == 0 && Geometry != null)
            ((System.Collections.IList)arguments[1]).Add(Geometry);
        if (method.Name == "GetData") arguments[1] = i == 0 ? Results : i == 1 && ReadMetrics ? "Automatic" : Filter;
        if (method.Name == "SetDataTree") Trees[i] = arguments[1];
        if (method.Name == "SetData" && i == 0) MetricOutput = arguments[1];
        return true;
    }
}
"@
$p2 = [Rhino.Geometry.Point3d]::new(2,0,0)
$p3 = [Rhino.Geometry.Point3d]::new(3,0,0)
$p4 = [Rhino.Geometry.Point3d]::new(4,0,0)
$p5 = [Rhino.Geometry.Point3d]::new(5,0,0)
$pane = [Galago.Core.Results.RayPassage]::new('facade','building',1,$p2,2,1)
$crown = [Galago.Core.Results.RayPassage]::new('plant-1','tree',0,$p3,3,0.6)
$contacts = [Galago.Core.Results.RayResult[]]@(
    [Galago.Core.Results.RayResult]@{Hit=$true;ObstacleType='building';HitPoint=$p5;EndPoint=$p5;Passages=[Galago.Core.Results.RayPassage[]]@($pane,$crown)}
    [Galago.Core.Results.RayResult]@{Hit=$true;ObstacleType='tree';HitPoint=$p4;EndPoint=$p4}
    [Galago.Core.Results.RayResult]@{Hit=$false;EndPoint=$p5;Passages=[Galago.Core.Results.RayPassage[]]@($pane)}
)
$contactResult = [Galago.Core.Results.IsovistResult]::new($eye,$view,$null,$contacts,'valid_2d',$null)
$emptyEye = [Galago.Core.Observers.PointObserver]::new($at,0,$null,'empty')
$emptyResult = [Galago.Core.Results.IsovistResult]::new($emptyEye,$view,$null,$null,'valid_2d',$null)
$access = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[OpticalGeometryAccess])
$assemblySolve = $assembly.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'Instance,NonPublic')
$assemblySolve.Invoke($assembly,@($access))
if ($assembly.RuntimeMessageLevel -ne [Grasshopper.Kernel.GH_RuntimeMessageLevel]::Warning -or $null -ne $access.MetricOutput) {
    throw 'Building Assembly without geometry must warn without publishing an obstacle'
}
$assembly.ClearRuntimeMessages()
$access.Geometry = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Rhino.Geometry.LineCurve])
$assemblySolve.Invoke($assembly,@($access))
if ($assembly.RuntimeMessageLevel -ne [Grasshopper.Kernel.GH_RuntimeMessageLevel]::Error -or $null -ne $access.MetricOutput) {
    throw 'Building Assembly with unsupported geometry must report an error'
}
$access.Results = [Galago.Core.Results.IsovistResultSet]::new([Galago.Core.Results.IsovistResult[]]@($contactResult,$emptyResult))
$geometry = [Galago.Grasshopper.Components.ReadIsovistGeometryComponent]::new()
$geometry.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($geometry,@($access))
foreach ($check in @(@(5,'5,4'),@(14,'5'),@(15,'2,2'),@(16,'3,4'))) {
    $tree = $access.Trees[[int]$check[0]]
    if (($tree.Branches[0].Value.X -join ',') -ne $check[1]) { throw "Incorrect hit points on port $($check[0])" }
    if ($check[0] -ge 14 -and ($tree.PathCount -ne 2 -or $tree.Branches[1].Count -ne 0)) { throw 'Lost empty observer branch' }
}
$geometry.GetType().GetMethod('SyncOutputs',[Reflection.BindingFlags]'Instance,NonPublic').Invoke(
    $geometry,@($geometry.GetType().GetMethod('RequiredOutputs',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($geometry,$null)))
$access.Trees.Clear()
$geometry.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($geometry,@($access))
$ports = @($geometry.Params.Output.Name)
$transparentIndex = [Array]::IndexOf($ports,'Transparent Hit Points')
if ($ports -contains 'Graph Edges' -or ($access.Trees[$transparentIndex].Branches[0].Value.X -join ',') -ne '2,2') {
    throw 'Optical points moved to an incorrect output after adapting ports'
}
'Optical obstacle contracts, deterministic passage and base-ray blockage metrics passed.'

$apply = [Galago.Grasshopper.Components.ApplyFilterComponent]::new()
$metricsComponent = [Galago.Grasshopper.Components.IsovistMetricsComponent]::new()
if (($apply.Params.Input.Name -join '|') -ne 'Hit Classes|Obstacle IDs|Observer IDs' -or
    $apply.Params.Output[0].GetType() -ne $geometry.Params.Input[1].GetType() -or
    $apply.Params.Output[0].GetType() -ne $metricsComponent.Params.Input[3].GetType()) { throw 'Shared filter wiring' }
$filter = [Galago.Core.Results.ResultFilter]::new(
    [Galago.Core.Results.HitClass]::Transparent,[string[]]@('facade'),[string[]]@('optical','empty'))
$data = [Galago.Core.Metrics.GridMetricData]::new($access.Results,'contact_ratio',$null,$filter)
if ($data.Values[0] -ne 2/3 -or $null -ne $data.Values[1]) { throw 'Use all base rays, with null for no sampled rays' }
$filter = [Galago.Core.Results.ResultFilter]::new(
    [Galago.Core.Results.HitClass]::Transparent,[string[]]@('facade'),[string[]]@('optical'))
$cells = [Galago.Core.Observers.GridCell[]]@(
    [Galago.Core.Observers.GridCell]@{CellIndex=3;ObserverId='optical'}
    [Galago.Core.Observers.GridCell]@{CellIndex=4;ObserverId='empty'}
)
$access.Results.GetType().GetProperty('Grids').SetValue($access.Results,[Galago.Core.Results.ResultGrid[]]@(
    [Galago.Core.Results.ResultGrid]::new('filter-grid',$cells)
))
$data = [Galago.Core.Metrics.GridMetricData]::new($access.Results,'contact_ratio',$null,$filter)
$collect = [Galago.Core.Display.HeatmapBuilder].GetMethod('Collect',$flags)
$heat = $collect.Invoke($null,@($data.Grids[0],$data,$data.ValueByObserverId))
$heatFlags = [Reflection.BindingFlags]'Instance,NonPublic'
$heatValues = $heat.GetType().GetProperty('Values',$heatFlags).GetValue($heat)
$missingCells = $heat.GetType().GetProperty('Missing',$heatFlags).GetValue($heat)
if ($data.Rows.Count -ne 1 -or $data.Grids[0].Cells[0].CellIndex -ne 3 -or
    $heatValues.Count -ne 1 -or $heatValues[0] -ne $data.Values[0] -or $missingCells.Count -ne 0) { throw 'Heatmap filter selection or value alignment' }
$noMatch = [Galago.Core.Results.ResultFilter]::new(
    [Galago.Core.Results.HitClass]::Transparent,[string[]]@('another-facade'),[string[]]@('optical'))
if ([Galago.Core.Metrics.GridMetricData]::new($access.Results,'contact_ratio',$null,$noMatch).Values[0] -ne 0) {
    throw 'A selected observer without matching contacts must retain zero'
}
$geometry.Params.Input[1].AddSource($apply.Params.Output[0])
$access.Filter = [Galago.Grasshopper.Parameters.ResultFilterGoo]::new($filter)
$access.Trees.Clear()
$geometry.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($geometry,@($access))
$ports = @($geometry.Params.Output.Name)
$glass = $access.Trees[[Array]::IndexOf($ports,'Transparent Hit Points')]
$wall = $access.Trees[[Array]::IndexOf($ports,'Opaque Hit Points')]
$plants = $access.Trees[[Array]::IndexOf($ports,'Plant Hit Points')]
if ($glass.PathCount -ne 1 -or ($glass.Branches[0].Value.X -join ',') -ne '2,2' -or
    $wall.DataCount -ne 0 -or $plants.DataCount -ne 0) { throw 'Geometry must apply the same three filter criteria' }
$metricsComponent.Params.Input[3].AddSource($apply.Params.Output[0])
$access.ReadMetrics = $true
$metricsComponent.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($metricsComponent,@($access))
if ($access.MetricOutput.Value.MetricName -ne 'contact_ratio' -or $access.MetricOutput.Value.Values[0] -ne $data.Values[0]) {
    throw 'Automatic Metric Data must publish the filtered contact ratio'
}
'Shared result filter passed for geometry, numeric data, and heatmap cells.'
