param([string]$PreviewPath, [string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$ns = 'Galago.Grasshopper.Components'
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$select = [Galago.Grasshopper.Components.IsovistMetricsComponent]::new()
$picker = [Galago.Grasshopper.Components.SelectMetricComponent]::new()
$picker.CreateAttributes()
$picker.Attributes.PerformLayout()
if ($picker -isnot [Grasshopper.Kernel.Special.GH_ValueList] -or $picker.ListMode -ne "DropDown" -or
    $picker.SelectedItems.Count -ne 1 -or $picker.SelectedItems[0].Name -ne "Automatic") { throw "Native picker default" }
$geometry = [Galago.Grasshopper.Components.ReadIsovistGeometryComponent]::new()
if ($geometry.Params.Output.Name -contains "Isovist Volumes") { throw "Numeric volume in geometry" }
if ($geometry.Name -ne "Result Geometry" -or $select.Name -ne "Result Metrics" -or $geometry.Params.Output.Count -ne 17 -or $geometry.Params.Output[9].Name -ne 'Isovist Meshes' -or
    $geometry.Params.Output[10].Name -ne 'Merged Boundaries' -or
    $geometry.Params.Output[10].Access -ne 'list') { throw 'Merged Boundaries port or existing geometry ports changed' }
$opticalOutputs = $geometry.Params.Output | Select-Object -Last 3
if (($opticalOutputs.Name -join '|') -ne 'Opaque Hit Points|Transparent Hit Points|Plant Hit Points' -or
    @($opticalOutputs | Where-Object Access -ne 'tree').Count) { throw 'Optical hit outputs' }
$geometry.CreateAttributes()
$syncPorts = $geometry.GetType().GetMethod('SyncOutputs',$flags)
$requiredPorts = $geometry.GetType().GetMethod('RequiredOutputs',$flags)
$requestedPorts = $geometry.GetType().GetField('requested',$flags)
$portsFor = $geometry.GetType().GetMethod('OutputsFor',[Reflection.BindingFlags]'Static,NonPublic')
$graphResults = [Galago.Core.Results.IsovistResultSet]::new()
$graphType = [Galago.Core.Results.VisibilityGraphData]
$graph = $graphType::new($false,$null,[int[][]]::new(0))
$graphResults.GetType().GetProperty('Graph').SetValue($graphResults,$graph)
$results3d = [Galago.Core.Results.IsovistResultSet]::new()
$results3d.GetType().GetProperty('Grids').SetValue($results3d,[Galago.Core.Results.ResultGrid[]]@(
    [Galago.Core.Results.ResultGrid]::new('spatial',$null,[Galago.Core.Fov.FovKind]::ThreeDimensional)
))
$results2d = [Galago.Core.Results.IsovistResultSet]::new()
$results2d.GetType().GetProperty('Grids').SetValue($results2d,[Galago.Core.Results.ResultGrid[]]@(
    [Galago.Core.Results.ResultGrid]::new('planar',$null,[Galago.Core.Fov.FovKind]::TwoDimensional)
))
function SetGeometryPorts([int]$mask) {
    $requestedPorts.SetValue($geometry,[Enum]::ToObject($requestedPorts.FieldType,$mask))
    $syncPorts.Invoke($geometry,@($requiredPorts.Invoke($geometry,$null)))
    $geometry.Attributes.PerformLayout()
}
$graphMask = [int]$portsFor.Invoke($null,@($graphResults))
$spatialMask = [int]$portsFor.Invoke($null,@($results3d))
$planarMask = [int]$portsFor.Invoke($null,@($results2d))
SetGeometryPorts $graphMask
if (($geometry.Params.Output.Name -join '|') -ne 'Observer IDs|Graph Nodes|Graph Edges|Graph Target IDs') { throw 'Graph output layout' }
$graphPort = $geometry.Params.Output[2]
$wire = [Grasshopper.Kernel.Parameters.Param_Line]::new()
$wire.AddSource($graphPort)
SetGeometryPorts $spatialMask
$names = $geometry.Params.Output.Name
if ($names -notcontains 'Isovist Meshes' -or $names -contains 'Isovist Boundaries' -or $names -contains 'Graph Nodes' -or
    !$geometry.Params.Output.Contains($graphPort) -or $wire.SourceCount -ne 1) { throw 'Spatial layout or wired graph port' }
$wire.RemoveAllSources()
SetGeometryPorts ($planarMask -bor $graphMask)
$names = $geometry.Params.Output.Name
if ($names -notcontains 'Merged Boundaries' -or $names -notcontains 'Graph Nodes' -or
    $names -contains 'Isovist Meshes') { throw 'Mixed 2D and graph layout' }
$select.CreateAttributes()
if ($select.Attributes.GetType() -ne [Grasshopper.Kernel.Attributes.GH_ComponentAttributes]) { throw "Custom dropdown still active" }
$map = [Galago.Grasshopper.Components.HeatmapComponent]::new()
$details = [Galago.Grasshopper.Components.DeconstructHeatmapComponent]::new()
if (($select.Params.Input.Name -join '|') -ne 'Results|Metric|Reference Direction|Filter' -or
    !$select.Params.Input[3].Optional) { throw 'Unexpected selector ports' }
if (($map.Params.Input.Name -join '|') -ne 'Metric Data|Style' -or !$map.Params.Input[1].Optional) { throw 'Unexpected heatmap inputs' }
if ($map.Params.Input[0].NickName -ne 'Data' -or $select.Params.Output[0].NickName -ne 'Data' -or
    ($details.Params.Output.NickName | Select-Object -Unique).Count -ne $details.Params.Output.Count) {
    throw 'Heatmap data labels must match at each end of the wire and detail outputs must be distinct.'
}
if (($map.Params.Output.Name -join '|') -ne 'Heatmap|Mesh|Legend' -or $map.Params.Output[1].Access -ne 'tree' -or
    $map.Params.Output[2].Access -ne 'tree') { throw 'Unexpected output structure' }
$styleComponent = [Galago.Grasshopper.Components.HeatmapStyleComponent]::new()
if (($styleComponent.Params.Input.Name -join '|') -ne 'Color Range|Palette Colors|Reverse Palette|Legend Steps|Legend Plane|Legend Size|Min|Max|Step|Round Precision' -or
    !$styleComponent.Params.Input[4].Optional -or !$styleComponent.Params.Input[5].Optional) { throw 'Legend style inputs' }
$raised = [Galago.Core.Observers.GridCell]@{
    CornerPoints=[Rhino.Geometry.Point3d[]]@([Rhino.Geometry.Point3d]::new(1,2,3))
    ObserverId='raised'
    EyeOffsetZ=1.5
}
$corner = $raised.CornerAtEye(0)
if ($corner.X -ne 1 -or $corner.Y -ne 2 -or $corner.Z -ne 4.5) { throw 'Grid and heatmap must use eye-level vertices' }
if ($details.Params.Output.Count -ne 9 -or $details.Params.Input[0].GetType() -ne $map.Params.Output[0].GetType()) { throw 'Details wiring failed' }
if ($a.GetType("$ns.MetricNamesComponent") -or $a.GetManifestResourceNames() -match 'metric_names') { throw 'Obsolete metric list still packaged' }
$choices = $select.GetType().GetMethod('Choices',[Reflection.BindingFlags]'Static,NonPublic')
foreach ($i in 0..2) {
    $keys = $choices.Invoke($null,@([Galago.Core.Fov.FovKind]$i))
    if ($keys[0] -ne @('mean_distance','area','volume')[$i]) { throw 'Wrong default metric' }
    if (($keys -contains 'volume') -ne ($i -eq 2) -or ($keys -contains 'area') -ne ($i -eq 1)) { throw 'Incorrect family filter' }
}
$set = [Galago.Core.Results.IsovistResultSet]::new($null,'empty',$null,[string[]]@('blocked'))
if (!$select.Params.Input[2].Optional -or $select.Params.Input[2].PersistentDataCount -ne 0) {throw 'Reference must have no fallback'}
if ($select.Params.Output[0].GetType() -ne $map.Params.Input[0].GetType()) {throw 'Metric Data wiring'}
$keys = $choices.Invoke($null,(,$null))
if (($picker.ListItems.Value -join '|') -ne ('automatic|' + ((@($keys) + @([Galago.Core.Results.VisibilityGraphData]::MetricNames)) -join '|'))) {throw 'Metric key mismatch'}
$picker.ListItems[0].Selected = $false
$picker.ListItems[3].Selected = $true
$chunk = [GH_IO.Serialization.GH_LooseChunk]::new("Metric")
$restored = [Galago.Grasshopper.Components.SelectMetricComponent]::new()
$restored.CreateAttributes()
if (!$picker.Write($chunk) -or !$restored.Read($chunk) -or $restored.SelectedItems.Count -ne 1 -or
    $restored.SelectedItems[0].Name -ne "Circularity" -or $restored.ListItems.Count -ne $picker.ListItems.Count) {throw "Metric selection round trip"}
Add-Type -TypeDefinition @"
public class MetricAccess : System.Reflection.DispatchProxy
{
    public object Results, Direction, Data;
    public string Metric;
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        int i = (int)arguments[0];
        if (method.Name == "GetData") {
            if (i == 2 && Direction == null) return false;
            arguments[1] = i == 0 ? Results : i == 1 ? Metric : Direction;
            return true;
        }
        if (method.Name == "SetData") Data = arguments[1];
        return true;
    }
}
"@
$access = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[MetricAccess])
$access.Results = $set
$solve = $select.GetType().GetMethod('SolveInstance',$flags)
foreach ($metric in 'Automatic','Ray Count','drift_angle','bad_metric') {
    $select.ClearData()
    $access.Metric = $metric
    $access.Data = $null
    $solve.Invoke($select,@($access))
    if ($metric -in 'drift_angle','bad_metric') {
        if ($null -ne $access.Data -or $select.RuntimeMessageLevel -ne 'Warning') {throw "Missing warning for $metric"}
    } elseif (!$access.Data -or $access.Data.Value.MetricName -ne @{'Automatic'='area';'Ray Count'='ray_count'}[$metric]) {throw "Metric selection failed for $metric"}
}
$access.Metric = 'Drift Angle'
foreach ($direction in [Rhino.Geometry.Vector3d]::ZAxis,[Rhino.Geometry.Vector3d]::XAxis) {
    $select.ClearData()
    $access.Direction = $direction
    $access.Data = $null
    $solve.Invoke($select,@($access))
    if (($direction.X -ne 0) -ne ($null -ne $access.Data)) {throw 'XY reference validation'}
}
$cells = [Galago.Core.Observers.GridCell[]]@(
    [Galago.Core.Observers.GridCell]@{CellIndex=0; ObserverId='zero'}
    [Galago.Core.Observers.GridCell]@{CellIndex=1; ObserverId='two'}
    [Galago.Core.Observers.GridCell]@{CellIndex=2; ObserverId='blocked'}
    [Galago.Core.Observers.GridCell]@{CellIndex=3; ObserverId='missing'}
)
$testGrids = [Galago.Core.Results.ResultGrid[]]@(
    [Galago.Core.Results.ResultGrid]::new('A',$cells)
    [Galago.Core.Results.ResultGrid]::new('B',$cells)
)
$set.GetType().GetProperty('Grids').SetValue($set,$testGrids)
$data = [Galago.Core.Metrics.GridMetricData]::new($set,'area')
$lookup = [Collections.Generic.Dictionary[string,double]]::new()
$lookup.Add('zero',0)
$lookup.Add('two',2)
$collect = [Galago.Core.Display.HeatmapBuilder].GetMethod('Collect',[Reflection.BindingFlags]'Static,NonPublic')
foreach ($grid in $data.Grids) {
    $row = $collect.Invoke($null,@($grid,$data,$lookup))
    $numbers = $row.GetType().GetProperty('Values',$flags).GetValue($row)
    $missing = $row.GetType().GetProperty('Missing',$flags).GetValue($row)
    $blocked = $row.GetType().GetProperty('Blocked',$flags).GetValue($row)
    if ($missing -join ',' -ne '3' -or !$blocked.Contains(2)) { throw 'Missing and excluded cells mixed' }
    if ($numbers -join ',' -ne '0,2' -or $blocked.Count -ne 1) { throw 'Each face must retain its center value, including zero' }
}
$bitmap = [Drawing.Bitmap]::new(330,128)
$g = [Drawing.Graphics]::FromImage($bitmap)
try {
    $g.Clear([Drawing.Color]::FromArgb(234,240,240))
    $g.SmoothingMode = 'AntiAlias'
    $snapshot = [Galago.Core.Display.HeatmapData]::new()
    $snapshot.MetricName = 'area'
    $snapshot.ColorMinimum = 0.0
    $snapshot.ColorMaximum = 35.2
    $snapshot.LegendColors = [Drawing.Color[]]([Galago.Core.Display.HeatmapStyle]::new().Colors)
    $map.GetType().GetProperty('PreviewMap',$flags).SetValue($map,$snapshot)
    $map.CreateAttributes()
    $map.Attributes.PerformLayout()
    $g.TranslateTransform(16,16)
    $g.ScaleTransform(2,2)
    $map.Attributes.GetType().GetMethod("DrawPanel",$flags).Invoke($map.Attributes,@($g))
    if ($PreviewPath) { $bitmap.Save($PreviewPath,[Drawing.Imaging.ImageFormat]::Png) }
} finally { $g.Dispose(); $bitmap.Dispose() }
'Results workflow passed: ports, defaults, grid identity, zero, exclusions, missing values and panel rendering.'


