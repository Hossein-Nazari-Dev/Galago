param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$component = [Galago.Grasshopper.Components.VisibilityGraphComponent]::new()
$quick = [Galago.Grasshopper.Components.QuickVisibilityGraphComponent]::new()
if (($component.Params.Input.Name -join '|') -ne 'Scene|Options|Run' -or
    !$component.Params.Input[1].Optional -or
    ($component.Params.Output.Name -join '|') -ne 'Results|Folder|Status|Run ID' -or
    ($quick.Params.Input.Name -join '|') -ne 'Boundary|Obstacles|Grid Spacing|Eye Offset Z|View Depth|Options|Run|Path' -or
    !$quick.Params.Input[1].Optional -or
    ($quick.Params.Output.Name -join '|') -ne 'Results|Folder|Status|Run ID') { throw 'Graph port contract' }
$component.CreateAttributes()
$quick.CreateAttributes()
if ($component.Attributes.GetType().Name -ne 'VisibilitySolverAttributes' -or
    $quick.Attributes.GetType() -ne [Grasshopper.Kernel.Attributes.GH_ComponentAttributes]) { throw 'Graph solver panel contract' }
$options = [Galago.Grasshopper.Components.SolverOptionsComponent]::new()
$options.CreateAttributes()
$component.Params.Input[1].AddSource($options.Params.Output[0])
$instance = [Reflection.BindingFlags]'Instance,NonPublic'
$syncOptions = $options.GetType().GetMethod('SyncInputs',$instance)
$syncOptions.Invoke($options,$null)
if (($options.Params.Input.Name -join '|') -ne 'Intersection Tolerance|Directed|View Depth|Focus on Run|Interactive' -or
    $options.Params.Input[4].PersistentData.AllData($true).Value -ne $true) {
    throw 'Graph settings must appear on Solver Options with Interactive enabled by default'
}

$view = [Galago.Core.Fov.Fov2D]::new(1.0,1.1,[Rhino.Geometry.Vector3d]::XAxis)
$sample = [Galago.Core.Fov.FovSampler]::Sample($view,0.2)
$observers = [object[]]@(
    foreach ($i in 0..2) {
        [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new($i,0,0),0,$sample,"node_$i")
    }
)
$scene = [Galago.Core.Environment.GalagoEnvironment]::new($observers)
Add-Type -TypeDefinition @"
public class GraphPortAccess : System.Reflection.DispatchProxy
{
    public object[] Inputs;
    public object[] Outputs = new object[4];
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        if (method.Name == "get_Iteration") return 0;
        var index = (int)arguments[0];
        if (method.Name == "GetData") {
            if (Inputs[index] == null) return false;
            arguments[1] = Inputs[index];
            return true;
        }
        if (method.Name == "SetData") Outputs[index] = arguments[1];
        return true;
    }
}
"@
$access = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[GraphPortAccess])
$interactiveProperty = [Galago.Grasshopper.Parameters.SolverOptionsGoo].GetProperty('GraphInteractive',$instance)
$access.Inputs = @([double]0.001,$true,[double]1.1,$false,$null)
$options.GetType().GetMethod('SolveInstance',$instance).Invoke($options,@($access))
if (!$interactiveProperty.GetValue($access.Outputs[0])) { throw 'An omitted Interactive value must enable Interactive mode' }
$access.Inputs = @([double]0.001,$true,[double]1.1,$false,$false)
$options.GetType().GetMethod('SolveInstance',$instance).Invoke($options,@($access))
if ($null -eq $access.Outputs[0] -or $interactiveProperty.GetValue($access.Outputs[0])) {
    throw 'An explicit False must enable Study mode'
}
$access.Inputs = @([Galago.Grasshopper.Parameters.SceneGoo]::new($scene),$access.Outputs[0],$true)
$access.Outputs = [object[]]::new(4)
$graphSolve = $component.GetType().GetMethod('SolveInstance',$instance)
$beforeSolve = $component.GetType().GetMethod('BeforeSolveInstance',$instance)
$beforeSolve.Invoke($component,$null)
$graphSolve.Invoke($component,@($access))
$graphOutput = $access.Outputs[0].Value.Graph
$firstRunId = $access.Outputs[0].Value.RunId
if (!$graphOutput.Directed -or $graphOutput.ViewDepth -ne 1.1 -or $graphOutput.EdgeCount -ne 2 -or
    $access.Outputs[2] -ne 'Solved' -or $access.Outputs[3] -ne $firstRunId.ToString('D')) {
    throw 'Graph solver must apply options and return the current status and Run ID'
}
if ($component.GetType().BaseType.BaseType.GetProperty('ObserverCount',$instance).GetValue($component) -ne 3 -or
    $component.GetType().BaseType.BaseType.GetProperty('EdgeCount',$instance).GetValue($component) -ne 2) {
    throw 'Panel must count nodes and edges from the current graph'
}
$originalScene = $access.Inputs[0]
$emptyScene = [Galago.Grasshopper.Parameters.SceneGoo]::new([Galago.Core.Environment.GalagoEnvironment]::new())
$runIds = [Collections.Generic.HashSet[guid]]::new()
[void]$runIds.Add($firstRunId)
foreach ($case in @(
    @{Name='Missing scene'; Scene=$null; Run=$true; Status='Failed'},
    @{Name='Empty scene'; Scene=$emptyScene; Run=$true; Status='Failed'},
    @{Name='Run off'; Scene=$originalScene; Run=$false; Status='Off'},
    @{Name='Following scenario'; Scene=$originalScene; Run=$true; Status='Solved'}
)) {
    $access.Inputs[0] = $case.Scene
    $access.Inputs[2] = $case.Run
    $access.Outputs = [object[]]::new(4)
    $component.ClearRuntimeMessages()
    $beforeSolve.Invoke($component,$null)
    $graphSolve.Invoke($component,@($access))
    if ($access.Outputs[2] -ne $case.Status -or
        ($null -ne $access.Outputs[0]) -ne ($case.Status -eq 'Solved') -or $null -ne $access.Outputs[1]) {
        throw "Unexpected outputs for $($case.Name)"
    }
    if ($case.Run) {
        if (!$access.Outputs[3] -or !$runIds.Add([guid]$access.Outputs[3])) { throw "Missing or repeated Run ID for $($case.Name)" }
    }
    elseif ($access.Outputs[3]) { throw 'Run off must not have a Run ID' }
}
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
$build = $solver.GetMethod('BuildSteps',$flags)
$eyes = [Rhino.Geometry.Point3d[]]@($observers.Eye)
$views = [Galago.Core.Fov.IFov[]]@($observers.Fov)
$occlusion = [Func[Rhino.Geometry.Point3d,Rhino.Geometry.Point3d,bool]]{param($a,$b) return $a.X -lt 1}
$progressType = $a.GetType('Galago.Core.Solvers.SolveProgress')
$progressAction = [Action`1].MakeGenericType($progressType)
$reports = [Collections.Generic.List[object]]::new()
$report = { param($value) $reports.Add($value) }.GetNewClosure() -as $progressAction
$graphs = [Collections.Generic.List[Galago.Core.Results.VisibilityGraphData]]::new()
$completeGraph = { param($value) $graphs.Add($value) }.GetNewClosure() -as [Action[Galago.Core.Results.VisibilityGraphData]]
$steps = $build.Invoke($null,@($eyes,$views,$false,1.1,0.001,$occlusion,$completeGraph,$true))
foreach ($step in $steps) { $reports.Add($step) }
$blocked = $graphs[0]
if (($blocked.Measure('connectivity') -join ',') -ne '0,1,1') {throw 'Blocked pair'}
if (($reports.Stage -join '|') -ne 'CheckingPairs|CheckingPairs|CheckingPairs|BuildingGraph' -or
    ($reports.CheckedPairs -join '|') -ne '0|1|2|3' -or
    @($reports | Where-Object { $_.TotalPairs -ne 3 }).Count -ne 0) {
    throw 'Progress must include checked pairs rejected by depth or obstructions'
}
$reports.Clear()
$solveWithProgress = $solver.GetMethod('Solve',$flags)
$measured = $solveWithProgress.Invoke($null,@($scene,$true,1.1,0.001,$report))
if ($reports[0].Stage -ne 'Preparing' -or $reports[0].TotalPairs -ne 3 -or
    $measured.Graph.EdgeCount -ne $directed.EdgeCount -or
    $reports[-1].CheckedPairs -ne $reports[-1].TotalPairs) { throw 'Progress changed the graph or lost a solve stage' }
$reports.Clear()
$steps = $build.Invoke($null,@([Rhino.Geometry.Point3d[]]@(),[Galago.Core.Fov.IFov[]]@(),$false,1.1,0.001,$occlusion,$completeGraph,$true))
foreach ($step in $steps) { $reports.Add($step) }
if ($reports.Count -ne 2 -or $reports[-1].Stage -ne 'BuildingGraph' -or $reports[-1].TotalPairs -ne 0) {
    throw 'An empty graph must finish without claiming any checked pairs'
}
$completeResults = [Collections.Generic.List[Galago.Core.Results.IsovistResultSet]]::new()
$complete = { param($value) $completeResults.Add($value) }.GetNewClosure() -as [Action[Galago.Core.Results.IsovistResultSet]]
$solveSteps = $solver.GetMethod('SolveSteps',$flags)
$steps = $solveSteps.Invoke($null,@($scene,$true,1.1,0.001,$complete,$true))
foreach ($step in $steps) {}
$interactiveEdges = $completeResults[0].Graph.Edges() | ForEach-Object { "$($_.Item1):$($_.Item2)" }
$studyEdges = $measured.Graph.Edges() | ForEach-Object { "$($_.Item1):$($_.Item2)" }
if ($completeResults.Count -ne 1 -or ($interactiveEdges -join '|') -ne ($studyEdges -join '|')) {
    throw 'Interactive and Study must produce the same ordered edges'
}
$steps = $solveSteps.Invoke($null,@($scene,$true,1.1,0.001,$complete,$true))
$cursor = [Collections.IEnumerable].GetMethod('GetEnumerator').Invoke($steps,$null)
$advance = [Collections.IEnumerator].GetMethod('MoveNext')
if (!$advance.Invoke($cursor,$null) -or !$advance.Invoke($cursor,$null)) { throw 'Expected to suspend partway through the graph run' }
[IDisposable].GetMethod('Dispose').Invoke($cursor,$null)
if ($completeResults.Count -ne 1) { throw 'A stopped graph run must never publish a result' }
$metric = [Galago.Core.Metrics.GridMetricData]::new($results,'connectivity',$null)
if (($metric.ObserverIds -join ',') -ne 'node_0,node_1,node_2' -or ($metric.Values -join ',') -ne '1,2,1') {throw 'Graph metrics alignment'}
$only = [Galago.Core.Results.ResultFilter]::new(0,$null,[string[]]@('node_1','node_0'))
$subset = [Galago.Core.Metrics.GridMetricData]::new($solver::Solve($scene,$false,$null,0.001),'clustering_coefficient',$null,$only)
if (($subset.ObserverIds -join ',') -ne 'node_0,node_1' -or ($subset.Values -join ',') -ne '1,1') {
    throw 'Filtering must retain source order and measure each selected node in the original graph'
}

$measureSubset = [Galago.Core.Results.VisibilityGraphData].GetMethod('Measure',$instance)
$factory = [Galago.Core.Results.VisibilityGraphData].GetMethod('FromOwnedAdjacency',$flags)
foreach ($isDirected in $false,$true) {
    $count = 80
    $adjacency = [int[][]]::new($count)
    foreach ($source in 0..($count - 1)) {
        $adjacency[$source] = [int[]]@(
            foreach ($target in 0..($count - 1)) {
                $key = if ($isDirected) { (2 * $source + $target) % 7 } else { ($source + $target) % 7 }
                if ($source -ne $target -and $key -lt 4) { $target }
            }
        )
    }
    $data = [Galago.Core.Results.VisibilityGraphData]::new($isDirected,$null,$adjacency)
    $denseValues = $data.Measure('clustering_coefficient')
    $mean = $data.Measure('mean_depth')
    $integration = $data.Measure('visual_integration')
    $visualControl = $data.Measure('visual_control')
    $chosen = [int[]]@(0,17,63,64,79)
    $subsetGraph = [Galago.Core.Results.VisibilityGraphData]::new($isDirected,$null,$adjacency)
    $sparseValues = $measureSubset.Invoke($subsetGraph,@('clustering_coefficient',$chosen))
    $selectedIntegration = $measureSubset.Invoke($subsetGraph,@('visual_integration',$chosen))
    $selectedMean = $measureSubset.Invoke($subsetGraph,@('mean_depth',$chosen))
    for ($i = 0; $i -lt $chosen.Length; $i++) {
        $node = $chosen[$i]
        $neighbors = $adjacency[$node]
        $links = 0
        foreach ($neighbor in $neighbors) {
            foreach ($target in $neighbors) {
                if ($adjacency[$neighbor] -contains $target) { $links++ }
            }
        }
        $expected = $links / ($neighbors.Length * ($neighbors.Length - 1))
        if ($denseValues[$node] -ne $expected -or $sparseValues[$i] -ne $expected) {
            throw "Clustering must match the reference count for directed=$isDirected at node $node"
        }
        $expectedControl = 0.0
        foreach ($target in $neighbors) {
            $degree = if ($isDirected) { @($adjacency | Where-Object { $_ -contains $target }).Count }
                else { $adjacency[$target].Length }
            $expectedControl += 1.0 / $degree
        }
        if ($visualControl[$node] -ne $expectedControl) {
            throw "Visual Control must match reference reciprocal degrees for directed=$isDirected at node $node"
        }
        $queue = [Collections.Generic.Queue[int]]::new()
        $distances = [Collections.Generic.Dictionary[int,int]]::new()
        $distances.Add($node,0)
        $queue.Enqueue($node)
        $sum = 0L
        while ($queue.Count -gt 0) {
            $current = $queue.Dequeue()
            foreach ($target in $adjacency[$current]) {
                if ($distances.ContainsKey($target)) { continue }
                $depth = $distances[$current] + 1
                $distances.Add($target,$depth)
                $sum += $depth
                $queue.Enqueue($target)
            }
        }
        $expectedMean = if ($distances.Count -eq $count) { $sum / ($count - 1) }
        $expectedIntegration = if ($distances.Count -eq $count) { ($count - 1) / $sum }
        if ($mean[$node] -ne $expectedMean -or $integration[$node] -ne $expectedIntegration -or
            $selectedMean[$i] -ne $expectedMean -or $selectedIntegration[$i] -ne $expectedIntegration) {
            throw "Depth and integration must match reference BFS for directed=$isDirected at node $node"
        }
    }
}
$adjacency = [int[][]]@([int[]]@(1),[int[]]@(0),[int[]]@())
$disconnected = $factory.Invoke($null,@($false,$null,$adjacency))
foreach ($key in 'mean_depth','visual_integration') {
    $values = $disconnected.Measure($key)
    if ($values.Length -ne 3 -or @($values | Where-Object { $null -ne $_ }).Count) {
        throw 'Disconnected undirected graphs must report unavailable depth and integration'
    }
}
$adjacency = [int[][]]@([int[]]@(1),[int[]]@())
$isolatedCopy = [Galago.Core.Results.VisibilityGraphData]::new($true,$null,$adjacency)
$control = $isolatedCopy.Measure('visual_control')
$calls = $isolatedCopy.Measure('mean_depth')
$calls[0] = 999
$adjacency[0][0] = 0
if ($control[0] -ne 1 -or $control[1] -ne 0 -or $isolatedCopy.Measure('mean_depth')[0] -ne 1 -or
    $isolatedCopy.Measure('visual_integration')[0] -ne 1 -or $null -ne $isolatedCopy.Measure('mean_depth')[1]) {
    throw 'External input and returned arrays must not mutate cached metrics'
}
'Visibility Graph passed: ports, open and blocked pairs, directed FOV, depth, clustering, control, integration and metric data.'
