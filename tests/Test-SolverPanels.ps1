param([string]$PreviewPath, [string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$ns = 'Galago.Grasshopper.Components'
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$options = [Galago.Grasshopper.Components.SolverOptionsComponent]::new()
$options.CreateAttributes()
if ($options.Params.Input.Count -ne 0 -or $options.Params.Output.Count -ne 1) { throw 'Unwired options must start with only an output' }
$syncInputs = $options.GetType().GetMethod('SyncInputs',$flags)
$line = [Galago.Grasshopper.Components.Isovist1DSolverComponent]::new()
$line.CreateAttributes()
$line.Params.Input[1].AddSource($options.Params.Output[0])
$syncInputs.Invoke($options,$null)
if (($options.Params.Input.Name -join '|') -ne 'Intersection Tolerance|Focus on Run|Interactive' -or
    !$options.Params.Input[2].PersistentData.AllData($true).Value) { throw 'Line of Sight must default to Interactive' }
$tolerance = $options.Params.Input[0]
$planar = [Galago.Grasshopper.Components.Isovist2DSolverComponent]::new()
$planar.CreateAttributes()
$planar.Params.Input[1].AddSource($options.Params.Output[0])
$syncInputs.Invoke($options,$null)
if (($options.Params.Input.Name -join '|') -ne 'Refine Boundary|Intersection Tolerance|Chord Error|Angular Threshold|Focus on Run|Interactive') { throw 'Incorrect port order' }
if ($options.Params.Input[1] -ne $tolerance -or !$options.Params.Input[3].AngleParameter) { throw 'Existing tolerance port or angle metadata lost' }
if (!$options.Params.Input[4].Optional -or $options.Params.Input[4].PersistentData.AllData($true).Value -ne $false) {
    throw 'Focus on Run must be optional and default off.'
}
$number = [Grasshopper.Kernel.Parameters.Param_Number]::new()
$options.Params.Input[2].AddSource($number)
$planar.Params.Input[1].RemoveAllSources()
$syncInputs.Invoke($options,$null)
if (($options.Params.Input.Name -join '|') -ne 'Intersection Tolerance|Chord Error|Focus on Run|Interactive' -or
    $options.Params.Input[1].Sources[0] -ne $number) { throw 'Changing solver type disconnected an existing settings wire' }
$fovPorts = [ordered]@{
    RayPovComponent = 'View Direction|View Depth'
    HorizontalPovComponent = 'View Direction|View Depth|Angle'
    ConePovComponent = 'View Direction|View Depth|Half Angle'
    SpatialPovComponent = 'View Direction|View Depth|Horizontal Angle|Vertical Angle|Up Direction|Angular Limits'
}
foreach ($entry in $fovPorts.GetEnumerator()) {
    $fov = [Activator]::CreateInstance($a.GetType("$ns.$($entry.Key)"))
    if (($fov.Params.Input.Name -join '|') -ne $entry.Value -or
        ($fov.Params.Output.Name -join '|') -ne 'FOV') { throw "Unexpected port order on $($fov.Name)" }
}
if ([Galago.Grasshopper.Components.SpatialPovComponent]::new().Name -ne 'Spatial FOV') { throw 'Spatial FOV name changed' }
$progressType = $a.GetType('Galago.Core.Solvers.SolveProgress')
$progressAction = [Action`1].MakeGenericType($progressType)
$reports = [Collections.Generic.List[object]]::new()
$report = { param($value) $reports.Add($value) }.GetNewClosure() -as $progressAction
$solverType = [Galago.Core.Solvers.IsovistSolver]
$solverCtor = $solverType.GetConstructors($flags) | Where-Object { $_.GetParameters().Length -eq 3 }
$eye = [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::Origin,0,$null,'progress_eye')
$scene = [Galago.Core.Environment.GalagoEnvironment]::new([object[]]@($eye))
$measured = $solverCtor.Invoke(@($scene,$null,$report)).ResultSet
$baseline = $solverType::new($scene).ResultSet
if ($reports[0].Stage -ne 'Preparing' -or $reports[0].TracedRays -ne 0 -or
    $reports[-1].TotalObservers -ne 1 -or $reports[-1].CompletedObservers -ne 1 -or
    $reports[-1].TotalRays -ne 0 -or $reports[-1].TracedRays -ne 0 -or
    $measured.Results[0].Status -ne $baseline.Results[0].Status) {
    throw 'Progress must report a completed observer with no sampled rays and preserve the result.'
}
$tracing = [Enum]::Parse($a.GetType('Galago.Core.Solvers.SolveStage'),'Tracing')
$liveSample = $progressType.GetConstructors()[0].Invoke(@($tracing,23,64,4800L,12000L))
$bitmap = [Drawing.Bitmap]::new(1368,232)
$g = [Drawing.Graphics]::FromImage($bitmap)
try {
    $g.Clear([Drawing.Color]::FromArgb(234,240,240))
    $g.SmoothingMode = 'AntiAlias'
    $x = [Rhino.Geometry.Vector3d]::XAxis
    $z = [Rhino.Geometry.Vector3d]::ZAxis

    # Build snapshots without calling Rhino native geometry routines.
    $view = [Galago.Core.Fov.Fov2D]::new([Math]::Tau,10,$x)
    $sample = [Galago.Core.Fov.FovSampler]::Sample($view,[Math]::PI/12)
    foreach ($d in 1..3) {
        $directions = switch ($d) {
            1 { $x }
            2 { $sample.Directions }
            3 {
                [Rhino.Geometry.Vector3d]::new(0,0,-1)
                foreach ($row in 1..11) {
                    $angle = $row * [Math]::PI / 12
                    foreach ($v in $sample.Directions) {
                        [Rhino.Geometry.Vector3d]::new($v.X*[Math]::Sin($angle),$v.Y*[Math]::Sin($angle),-[Math]::Cos($angle))
                    }
                }
                $z
            }
        }
        $observer = [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::Origin,0,$sample,'obs_001')
        $rays = [Galago.Core.Results.RayResult[]]@(
            foreach ($v in $directions) {
                $dist = if ($v.X -gt 0.4) { 4 / $v.X } else { 10 }
                $r = [Galago.Core.Results.RayResult]@{
                    EndPoint = [Rhino.Geometry.Point3d]::new($v.X*$dist,$v.Y*$dist,$v.Z*$dist)
                    Distance = $dist
                    Hit = $dist -lt 10
                }
                if ($d -eq 2 -and $r.Hit) { $r.GetType().GetProperty('IsRefinement').SetValue($r,$true) }
                $r
            }
        )
        $result = [Galago.Core.Results.IsovistResult]::new($observer,$view,$null,$rays,"valid_${d}d",$null)
        $result.GetType().GetField('<FovKind>k__BackingField',$flags).SetValue($result, [Galago.Core.Fov.FovKind]([int]$d-1))
        if ($d -eq 3) {
            $layout = [Activator]::CreateInstance($a.GetType('Galago.Core.Fov.SpatialSampleLayout'),@(24,$true,$true,$true,13))
            $result.GetType().GetField('<SpatialLayout>k__BackingField',$flags).SetValue($result,$layout)
        }
        $plotType = $a.GetType("$ns.SolverPlot")
        if ($d -eq 2) {
            $grid = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Galago.Core.Observers.GridObserver])
            $ctor = $plotType.GetConstructors() | Where-Object { $_.GetParameters().Length -eq 2 }
            $pointPlot = $ctor.Invoke(@(,([object[]]@($observer))) + @($null))
            $plot = $ctor.Invoke(@(,([object[]]@($grid))) + @($null))
            $cases = @{
                Point = $pointPlot
                Points = $ctor.Invoke(@(,([object[]]@($observer))) + @($pointPlot))
                Grid = $plot
                Grids = $ctor.Invoke(@(,([object[]]@($grid))) + @($plot))
                Mixed = $ctor.Invoke(@(,([object[]]@($grid,$observer))) + @($null))
            }
            $g.ResetTransform()
            $g.TranslateTransform(684,116)
            foreach ($key in $cases.Keys) {
                if ($plotType.GetProperty("Caption",$flags).GetValue($cases[$key]) -ne $key) { throw $key }
                $cases[$key].GetType().GetMethod("Draw",$flags).Invoke($cases[$key],@($g))
            }
        } else {
            $plot = [Activator]::CreateInstance($plotType,@($result))
        }
        foreach ($mode in 'Solver','Compact') {
            $c = [Activator]::CreateInstance($a.GetType("$ns.Isovist${d}D${mode}Component"))
            $c.CreateAttributes()
            $c.Attributes.PerformLayout()
            if (($c.Params.Output.Name -join "|") -ne "Results|Folder|Status|Run ID") { throw $c.Name }
            if ($mode -eq 'Compact') {
                if ($c.Attributes.GetType() -ne [Grasshopper.Kernel.Attributes.GH_ComponentAttributes]) { throw "Unexpected Quick panel on $($c.Name)" }
                if ($c.Params.Input.Count -ne 7 -or !$c.Params.Input[6].Optional -or $c.Params.Input[6].Name -ne "Path") { throw $c.Name }
                $c.Name
                continue
            }
            if ($c.Attributes.GetType() -ne $a.GetType("$ns.VisibilitySolverAttributes")) { throw $c.Name }
            $props = @{ Plot=$plot; SolveState='Solved'; HasResults=$true; Refined=($d -eq 2); AddedRays=[long]@($rays | Where-Object Hit).Count; RayCount=[long]$rays.Count; ObserverCount=1L; SolveMilliseconds=5.0 }
            if ($d -eq 2) { $props.ObserverCount = 13L; $props.RayCount = 936L }
            foreach ($key in $props.Keys) { $a.GetType("$ns.VisibilitySolverComponent").GetProperty($key,$flags).SetValue($c,$props[$key]) }
            $g.ResetTransform()
            $g.TranslateTransform(10+456*($d-1),10)
            $g.ScaleTransform(2,2)
            $theme = $a.GetType("Galago.Grasshopper.Hub.HubTheme")
            $static = [Reflection.BindingFlags]"NonPublic,Static"
            $ink = $theme.GetField("Ink",$static).GetValue($null)
            $theme.GetMethod("Box",$static).Invoke($null,@($g,[Drawing.RectangleF]::new(0,0,218,104),$ink,$ink,[float]6,[float]1))
            $draw = $c.Attributes.GetType().GetMethod('DrawPanel',$flags)
            $draw.Invoke($c.Attributes,@($g))
            $ownerType = $a.GetType("$ns.VisibilitySolverComponent")
            $ownerType.GetProperty('LiveProgress',$flags).SetValue($c,$liveSample)
            $ownerType.GetProperty('LiveElapsed',$flags).SetValue($c,[TimeSpan]::FromSeconds(15))
            $draw.Invoke($c.Attributes,@($g))
            $ownerType.GetProperty('PublicationStatus',$flags).SetValue($c,'Loading results')
            $draw.Invoke($c.Attributes,@($g))
            $ownerType.GetProperty('PublicationStatus',$flags).SetValue($c,$null)
            $ownerType.GetProperty('LiveProgress',$flags).SetValue($c,$null)
            $c.Name
        }
    }
    if ($PreviewPath) { $bitmap.Save($PreviewPath,[Drawing.Imaging.ImageFormat]::Png) }
} finally { $g.Dispose(); $bitmap.Dispose() }

$activity = [Drawing.Bitmap]::new(220,104)
$g = [Drawing.Graphics]::FromImage($activity)
function Get-ActivityFrame($solver, $progress, $elapsed) {
    $ownerType.GetProperty('LiveProgress',$flags).SetValue($solver,$progress)
    $ownerType.GetProperty('LiveElapsed',$flags).SetValue($solver,[TimeSpan]::FromMilliseconds($elapsed))
    $g.Clear([Drawing.Color]::Black)
    $draw = $solver.Attributes.GetType().GetMethod('DrawPanel',$flags)
    $draw.Invoke($solver.Attributes,@($g)) > $null
    $g.Flush()
    $pixels = foreach ($y in 39..89) {
        foreach ($x in 18..68) { $activity.GetPixel($x,$y).ToArgb() }
    }
    $pixels -join ','
}
try {
    foreach ($d in 1..3) {
        $animated = [Activator]::CreateInstance($a.GetType("$ns.Isovist${d}DSolverComponent"))
        $animated.CreateAttributes()
        $idle = Get-ActivityFrame $animated $null 0
        $start = Get-ActivityFrame $animated $liveSample 0
        $next = Get-ActivityFrame $animated $liveSample 800
        if ($start -eq $next -or $idle -eq $start -or $idle -eq $next) {
            throw "$($animated.Name) preview must animate while progress is active."
        }
        if ((Get-ActivityFrame $animated $null 800) -ne $idle) {
            throw "$($animated.Name) animation must stop when progress is cleared."
        }
    }
} finally { $g.Dispose(); $activity.Dispose() }

$animatedGraph = [Galago.Grasshopper.Components.VisibilityGraphComponent]::new()
$animatedGraph.CreateAttributes()
$draw = $animatedGraph.Attributes.GetType().GetMethod('DrawPanel',$flags)
$checking = [Enum]::Parse($a.GetType('Galago.Core.Solvers.SolveStage'),'CheckingPairs')
$graphProgress = $progressType.GetConstructors()[0].Invoke(@($checking,0,60,0L,0L))
$ownerType.GetProperty('LiveProgress',$flags).SetValue($animatedGraph,$graphProgress)
$activity = [Drawing.Bitmap]::new(220,104)
$g = [Drawing.Graphics]::FromImage($activity)
try {
    function DrawGraphActivity([int]$milliseconds) {
        $ownerType.GetProperty('LivePairElapsed',$flags).SetValue($animatedGraph,[TimeSpan]::FromMilliseconds($milliseconds))
        $g.Clear([Drawing.Color]::Black)
        $draw.Invoke($animatedGraph.Attributes,@($g))
    }

    DrawGraphActivity 0
    $seed = $activity.GetPixel(18,68).ToArgb()
    $unreached = $activity.GetPixel(30,48).ToArgb()
    $edge = $activity.GetPixel(24,58).ToArgb()
    if ($seed -eq $unreached) { throw 'Only the first graph node should start lit' }
    DrawGraphActivity 320
    if ($activity.GetPixel(24,58).ToArgb() -eq $edge -or
        $activity.GetPixel(30,48).ToArgb() -ne $unreached) { throw 'The pulse must travel along the edge before lighting the next node' }
    DrawGraphActivity 700
    if ($activity.GetPixel(30,48).ToArgb() -ne $seed -or
        $activity.GetPixel(34,83).ToArgb() -ne $unreached) { throw 'Graph nodes must light in sequence' }
    $ownerType.GetProperty('LiveProgress',$flags).SetValue($animatedGraph,$null)
    DrawGraphActivity 700
    if ($activity.GetPixel(18,68).ToArgb() -ne $unreached) { throw 'An idle graph must stop the wave' }
} finally { $g.Dispose(); $activity.Dispose() }
