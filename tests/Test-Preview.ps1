param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$inspect = [Galago.Grasshopper.Components.InspectObserversComponent]::new()
if (($inspect.Params.Output.Name -join '|') -ne 'Summary|Observer IDs|Eye Points|Ray Counts|View Depth') { throw 'Inspect Observers port order' }
$inspectResults = [Galago.Grasshopper.Components.InspectResultsComponent]::new()
if (($inspectResults.Params.Output.Name -join '|') -ne 'Summary|Observer IDs|Observer Statuses|Ray Counts|Obstacle Hit Counts|Excluded Observer IDs|Invalid Observer IDs|Invalid Points|Excluded Points|Invalid Rays') {throw 'Inspect Results port order'}
$grid = [Galago.Grasshopper.Components.GridObserverComponent]::new()
if (($grid.Params.Input.Name -join '|') -ne 'Boundary|Eye Offset Z|Sampled FOV|Grid Spacing|Grid ID') { throw 'Grid Observer port contract' }
$pathComponent = [Galago.Grasshopper.Components.PathObserverComponent]::new()
$surfaceComponent = [Galago.Grasshopper.Components.SurfaceObserverComponent]::new()
if (($pathComponent.Params.Input.Name -join '|') -ne 'Path|Eye Offset Z|Sampled FOV|Station Spacing|Ribbon Width|Follow Path|Path ID' -or
    ($surfaceComponent.Params.Input.Name -join '|') -ne 'Surface|Eye Offset Z|Sampled FOV|Grid Spacing|Surface ID' -or
    $pathComponent.Params.Output[0].GetType() -ne $surfaceComponent.Params.Output[0].GetType()) { throw 'Path or surface component contract' }
$pointComponent = [Galago.Grasshopper.Components.PointObserverComponent]::new()
if (($pointComponent.Params.Input.Name -join '|') -ne 'Base Point|Eye Offset Z|Sampled FOV|Observer ID' -or
    ($pointComponent.Params.Input.NickName -join '|') -ne 'Point|Eye Z|Sampled|ID') {
    throw 'Point Observer requires distinct full names and compact canvas labels.'
}
foreach ($observer in @($pointComponent,$grid,$pathComponent,$surfaceComponent)) {
    if ($observer.Params.Output.Count -ne 1 -or $observer.Params.Output[0].Name -ne 'Observer' -or
        $observer.Params.Output[0].NickName -ne 'Observer') { throw "Expected one Observer output on $($observer.Name)" }
}
if ((@($pointComponent,$pathComponent,$grid,$surfaceComponent).Name -join '|') -ne 'Point Observer|Path Observer|Grid Observer|Surface Observer' -or
    (@($pointComponent,$pathComponent,$grid,$surfaceComponent).NickName -join '|') -ne 'PointObs|PathObs|GridObs|SurfaceObs') {
    throw 'Observer titles and nicknames must use the same naming pattern.'
}
$p = [Galago.Grasshopper.Components.PreviewComponent]::new()
$p.CreateAttributes()
if ($p.SubCategory -ne 'Utilities' -or $p.Params.Input.Count -ne 1) { throw 'Preview registration' }
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$sync = $p.GetType().GetMethod('SyncOutputs',$flags)
$required = $p.GetType().GetMethod('RequiredOutputs',$flags)
$requested = $p.GetType().GetField('requested',$flags)
$family = $p.GetType().GetMethod('OutputsFor',[Reflection.BindingFlags]'Static,NonPublic')
$raw = [Galago.Core.Fov.Fov2D]::new([Math]::Tau,10,[Rhino.Geometry.Vector3d]::XAxis)
$sample = [Galago.Core.Fov.FovSampler]::Sample($raw,0.2)
$point = [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::Origin,1.5,$sample)
$scene = [Galago.Core.Environment.GalagoEnvironment]::new([object[]]@($point),$null,$null)
function CheckPreviewPorts($mask,$names) {
    $requested.SetValue($p,[Enum]::ToObject($requested.FieldType,[int]$mask))
    $sync.Invoke($p,@($required.Invoke($p,$null)))
    if (($p.Params.Output.Name -join '|') -ne $names) { throw "Expected $names. Got $($p.Params.Output.Name)" }
    $p.Attributes.PerformLayout()
}
CheckPreviewPorts ($family.Invoke($null,@($raw))) 'FOV Boundary'
CheckPreviewPorts ($family.Invoke($null,@($sample))) 'FOV Boundary|Sampled Rays'
CheckPreviewPorts ($family.Invoke($null,@($point))) 'FOV Boundary|Sampled Rays|Eye Points'
foreach ($observerType in [Galago.Core.Observers.PathObserver],[Galago.Core.Observers.SurfaceObserver]) {
    $observerSource = [System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($observerType)
    CheckPreviewPorts ($family.Invoke($null,@($observerSource))) 'FOV Boundary|Sampled Rays|Eye Points|Grid Mesh'
}
CheckPreviewPorts ($family.Invoke($null,@($scene))) 'FOV Boundary|Sampled Rays|Eye Points'
CheckPreviewPorts 15 'FOV Boundary|Sampled Rays|Eye Points|Grid Mesh'
CheckPreviewPorts 31 'FOV Boundary|Sampled Rays|Eye Points|Grid Mesh|Obstacles'
$wire = [Grasshopper.Kernel.Parameters.Param_Mesh]::new()
$port = $p.Params.Output[3]
$wire.AddSource($port)
CheckPreviewPorts 1 'FOV Boundary|Grid Mesh'
if ($p.Params.Output[1] -ne $port -or $wire.SourceCount -ne 1) { throw 'Lost wired mesh' }
CheckPreviewPorts 15 'FOV Boundary|Sampled Rays|Eye Points|Grid Mesh'
$wire.RemoveAllSources()
CheckPreviewPorts 1 'FOV Boundary'
'Preview output transitions and wired port preservation passed.'
