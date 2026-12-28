param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$scene = [Galago.Grasshopper.Components.EnvironmentComponent]::new()
$reader = [Galago.Grasshopper.Components.ReadJsonComponent]::new()
$open = [Galago.Grasshopper.Components.OpenDirectoryComponent]::new()
if ($scene.Name -ne 'Scene' -or $scene.NickName -ne 'Scene' -or
    $scene.ComponentGuid -ne [guid]'71E1567E-72A8-4349-B3E8-36B931308E52') { throw 'Scene name or identity' }
foreach ($solver in @(
    [Galago.Grasshopper.Components.Isovist1DSolverComponent]::new(),
    [Galago.Grasshopper.Components.Isovist2DSolverComponent]::new(),
    [Galago.Grasshopper.Components.Isovist3DSolverComponent]::new(),
    [Galago.Grasshopper.Components.VisibilityGraphComponent]::new()
)) {
    if ($solver.Params.Input[0].Name -ne 'Scene' -or
        $solver.Params.Input[0].GetType() -ne $scene.Params.Output[0].GetType()) {
        throw "Shared Scene port on $($solver.Name)"
    }
}
if (($scene.Params.Output.Name -join '|') -ne 'Scene|Folder' -or
    $open.Params.Input[0].GetType() -ne $scene.Params.Output[1].GetType()) {throw 'Folder wiring'}
$open.CreateAttributes()
$open.Attributes.PerformLayout()
$openFlags = [Reflection.BindingFlags]'NonPublic,Instance'
$openAttributes = $open.Attributes.GetType()
$openButton = $openAttributes.GetField('button',$openFlags).GetValue($open.Attributes)
$openCard = $openAttributes.BaseType.GetField('m_innerBounds',$openFlags).GetValue($open.Attributes)
$folderAttributes = $open.Params.Input[0].Attributes
$folderGrip = $folderAttributes.InputGrip
if (!$folderAttributes.HasInputGrip -or !$folderAttributes.IsPickRegion($folderGrip) -or
    ($openCard.Left - $folderGrip.X) -notin (0..3) -or
    $folderGrip.Y -ne ($openCard.Top + $openCard.Height / 2)) {
    throw 'Open Directory Folder grip must be selectable and centered next to the left card edge'
}
if ($open.Params.Input[0].Access -ne 'tree' -or
    !$open.Attributes.Bounds.Contains($openButton) -or $openButton.Width -lt 100 -or
    !$open.Attributes.IsPickRegion([Drawing.PointF]::new($openButton.Left + 5,$openButton.Top + 5))) {
    throw 'Open Directory must keep its Folder input and a selectable button inside the card'
}
if (($scene.Params.Input.Name -join '|') -ne 'Observer Sources|Obstacles|Scene Name|Path|Write|Scene Options') {throw 'Scene inputs'}
if ($scene.Params.Input[4].PersistentData.AllData($true).Value -ne $false) {throw 'Write must default off'}
if ($reader.Params.Output[0].GetType() -ne $scene.Params.Output[0].GetType()) {throw 'Scene output type'}
# Fail if the disabled component requests any scene data or publishes an output.
Add-Type -TypeDefinition @"
public class DisabledSceneAccess : System.Reflection.DispatchProxy
{
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        if (method.Name != "GetData" || (int)arguments[0] != 4)
            throw new System.InvalidOperationException("Unexpected access " + method.Name);
        arguments[1] = false;
        return true;
    }
}
"@
$access = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[DisabledSceneAccess])
$solve = $scene.GetType().GetMethod('SolveInstance',[Reflection.BindingFlags]'NonPublic,Instance')
$solve.Invoke($scene,@($access))
if ($scene.RuntimeMessageLevel -ne [Grasshopper.Kernel.GH_RuntimeMessageLevel]::Warning) {throw 'Disabled scene must warn'}
$t = $a.GetType('Galago.Grasshopper.Scenes.SceneFiles')
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$write = $t.GetMethod('Write',$flags)
$read = $t.GetMethod('Read',$flags)
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot ("../artifacts/test-" + [guid]::NewGuid().ToString('N'))))
function NewTestScene([string]$name, [double]$depth) {
    $fov = [Galago.Core.Fov.Fov2D]::new(1.5,$depth,[Rhino.Geometry.Vector3d]::YAxis)
    $sample = [Galago.Core.Fov.FovSampler]::Sample($fov,0.12)
    $p = [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(1,2,3),1.6,$sample,'eye')
    return [Galago.Core.Environment.GalagoEnvironment]::new([object[]]@($p),$null,$name)
}
try {
    $component = [Galago.Grasshopper.Components.SceneOptionsComponent]::new()
    if (!$scene.Params.Input[5].Optional -or $component.Params.Output[0].GetType() -ne $scene.Params.Input[5].GetType()) {throw "Scene options wiring"}
    if (($component.Params.Input.Name -join "|") -ne "Obstacle Clearance|Boundary Clearance") {throw "Clearance inputs"}
    $one = NewTestScene '' 15
    $one = [Galago.Core.Environment.GalagoEnvironment]::new($one.ObserverSources,$null,$one.SceneName,[Galago.Core.Environment.SceneOptions]::new(0.25,0.12))
    $path = $write.Invoke($null,@($one,$root,'Meters'))
    if (!$path.EndsWith('Unknown\scene.json')) {throw $path}
    $loaded = $read.Invoke($null,@($path,'Meters'))
    if ($loaded.Options.ObstacleClearance -ne 0.25 -or $loaded.Options.BoundaryClearance -ne 0.12) {throw "Clearance round trip"}
    $p = $loaded.Observers[0]
    if ($p.Eye.Z -ne 4.6 -or $p.ObserverId -ne 'eye' -or $p.SampledFov.RaySpacing -ne 0.12 -or
        $p.SampledFov.Directions.Count -ne $one.Observers[0].SampledFov.Directions.Count) {throw 'Point or sample data changed'}
    $folder = [IO.Path]::GetDirectoryName($path)
    if ($loaded.ScenePath -ne $folder -or $one.ScenePath -ne $folder) {throw 'Scene folder lost'}
    $command = $open.GetType().GetMethod('ExplorerCommand',$flags)
    $start = $command.Invoke($null,@($folder))
    if (!$start.UseShellExecute -or $start.Verb -ne 'open' -or $start.FileName -cne $folder -or
        $start.ArgumentList.Count -ne 0) {throw 'Explorer must open the validated directory through the Windows shell'}
    $instanceFlags = [Reflection.BindingFlags]'NonPublic,Instance'
    $openSolve = $open.GetType().GetMethod('SetFolder',$instanceFlags)
    $target = $open.GetType().GetField('folder',$instanceFlags)
    foreach ($value in $folder,$path,"$folder\missing",'relative',$folder) {
        $inputData = [Grasshopper.Kernel.Data.GH_Structure[Grasshopper.Kernel.Types.GH_String]]::new()
        $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new($value))
        $openSolve.Invoke($open,(,$inputData))
        if (($value -eq $folder) -ne ($target.GetValue($open) -eq $folder)) {throw "Unexpected target for $value"}
    }
    $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new(''))
    $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new('"' + $folder + '\"'),[Grasshopper.Kernel.Data.GH_Path]::new(1))
    $openSolve.Invoke($open,(,$inputData))
    if ($target.GetValue($open) -cne $folder) { throw 'Empty branches and equivalent folder paths must resolve to one folder' }
    $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new($root))
    $openSolve.Invoke($open,(,$inputData))
    if ($null -ne $target.GetValue($open)) {throw 'Ambiguous folder selection'}
    $missingFolder = $false
    try { $command.Invoke($null,@("$folder\missing")) > $null }
    catch { $missingFolder = $_.Exception.InnerException -is [IO.DirectoryNotFoundException] }
    if (!$missingFolder) { throw 'Open must recheck the directory immediately before asking the shell to open it' }
    $log = $a.GetType('Galago.Grasshopper.Scenes.SimulationLog').GetMethod('Append',$flags)
    $diagnose = $a.GetType('Galago.Core.Solvers.BoundaryDiagnostic').GetMethod('Describe',$flags)
    $rays = [Galago.Core.Results.RayResult[]]@([Galago.Core.Results.RayResult]@{Distance=0.0002; Hit=$true; ObstacleId='wall'})
    $message = $diagnose.Invoke($null,@($p,$rays,1,-1,$false,$null,0.001))
    if ($message -notlike '*Eye (1, 2, 4.6)*Too few vertices*remaining 1*') { throw $message }
    $small = $diagnose.Invoke($null,@($p,$rays,3,-1,$true,0.0000001,0.001))
    if ($small -notlike '*tolerance squared*') {throw $small}
    $record = [Galago.Core.Results.IsovistResult]::new($p,$p.SampledFov.Fov,$null,$rays,'invalid_2d',[string[]]@($message))
    $set = [Galago.Core.Results.IsovistResultSet]::new([Galago.Core.Results.IsovistResult[]]@($record),'invalid',[string[]]@($message))
    $settings = [Galago.Core.Solvers.SolverOptions]::Default
    $files = $a.GetType('Galago.Grasshopper.Scenes.ResultFiles')
    $create = $files.GetMethod('CreateFolder',$flags)
    $save = $files.GetMethod('Save',$flags)
    $reload = $files.GetMethod('Load',$flags)
    $graphFolder = $create.Invoke($null,@($folder,'Visibility Graph'))
    $graph = [Galago.Core.Solvers.VisibilityGraphSolver]::Solve($loaded,$false,$null,0.001)
    $runId = [guid]::NewGuid()
    $graph.GetType().GetProperty('RunId').SetValue($graph,$runId)
    $save.Invoke($null,@($graphFolder,$loaded,'Visibility Graph',$settings,$graph))
    $restoredGraph = $reload.Invoke($null,@($graphFolder,'Visibility Graph'))
    if ($restoredGraph.Count -ne $graph.Count -or $restoredGraph.Graph.EdgeCount -ne $graph.Graph.EdgeCount -or
        $restoredGraph.RunId -ne $runId) { throw 'Saved graph reload must retain its Run ID' }
    $graphManifest = Get-Content -LiteralPath (Join-Path $graphFolder 'results.json') -Raw | ConvertFrom-Json
    if ($graphManifest.graph.directed -or $graphManifest.graph.edges -ne 'edges.csv' -or
        !(Test-Path -LiteralPath (Join-Path $graphFolder 'edges.csv')) -or
        (Import-Csv -LiteralPath (Join-Path $graphFolder 'metrics.csv')).connectivity -ne '0' -or
        $read.Invoke($null,@($graphFolder,'Meters')).Observers.Count -ne 1) {throw 'Graph export and scene reload'}

    foreach ($case in @(@('Canonical','A, comma'), @('Escaped','A, "quoted"'))) {
        $quotedObservers = [object[]]@(
            [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(0,0,0),0,$p.SampledFov,$case[1]),
            [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(1,0,0),0,$p.SampledFov,'B'),
            [Galago.Core.Observers.PointObserver]::new([Rhino.Geometry.Point3d]::new(2,0,0),0,$p.SampledFov,'C')
        )
        $withEdges = [Galago.Core.Environment.GalagoEnvironment]::new($quotedObservers)
        $withEdges.GetType().GetProperty('Units').SetValue($withEdges,'Meters')
        $chain = [Galago.Core.Solvers.VisibilityGraphSolver]::Solve($withEdges,$false,1.1,0.001)
        $chainFolder = $create.Invoke($null,@($folder,"Graph CSV $($case[0])"))
        $save.Invoke($null,@($chainFolder,$withEdges,'Quick Visibility Graph',$settings,$chain))
        $reverseEdge = '"B","' + $case[1].Replace('"','""') + '",1'
        Add-Content -LiteralPath (Join-Path $chainFolder 'edges.csv') -Value '"C","B",1',$reverseEdge
        $reloadedChain = $reload.Invoke($null,@($chainFolder,'Quick Visibility Graph'))
        if ($reloadedChain.ObserverIds[0] -ne $case[1] -or $reloadedChain.Graph.EdgeCount -ne 2 -or
            ($reloadedChain.Graph.Measure('connectivity') -join '|') -ne '1|2|1' -or
            ($reloadedChain.Graph.Measure('mean_depth') -join '|') -ne '1.5|1|1.5') {
            throw "$($case[0]) CSV reload must preserve IDs, duplicate edge handling and graph metrics"
        }
    }
    $dataset = $create.Invoke($null,@($folder,'Isovist 2D'))
    if ($dataset -ne (Join-Path $folder 'Results/Isovist 2D')) {throw 'Wrong dataset folder'}
    $csv = Join-Path $dataset 'metrics.csv'
    $raw = Join-Path $dataset 'rays.csv'
    $manifest = Join-Path $dataset 'results.json'
    $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$set))
    $restoredResult = $reload.Invoke($null,@($dataset,'Isovist 2D'))
    if ($restoredResult.Status -ne 'invalid' -or $restoredResult.Results[0].Rays[0].ObstacleId -ne 'wall' -or
        $restoredResult.Results[0].Rays[0].Distance -ne 0.0002) { throw 'Saved isovist reload' }
    $meta = Get-Content $manifest -Raw | ConvertFrom-Json
    if ($meta.format -ne 'Galago.Results' -or $meta.observers[0].observerId -ne 'eye' -or $meta.units -ne 'Meters') {throw 'Result manifest'}
    if ((Import-Csv $csv).ray_count -ne '1' -or (Import-Csv $raw).obstacle_id -ne 'wall') {throw 'CSV rows'}
    $empty = [Galago.Core.Results.IsovistResultSet]::new($null,'empty',$null)
    $otherFolder = $create.Invoke($null,@($folder,'Quick Isovist 2D'))
    $save.Invoke($null,@($otherFolder,$loaded,'Quick Isovist 2D',$settings,$empty))
    $locked = [IO.File]::OpenRead($raw)
    try {
        $rejected = $false
        try { $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$empty)) } catch { $rejected = $true }
        if (!$rejected -or (Import-Csv $csv).ray_count -ne '1') {throw 'Locked output rollback failed'}
    } finally { $locked.Dispose() }
    $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$empty))
    if (@(Import-Csv $csv).Count -or @(Import-Csv $raw).Count) {throw 'Stale data on recompute'}
    [IO.File]::WriteAllText($raw,'foreign')
    $rejected = $false
    try { $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$set)) } catch { $rejected = $true }
    if (!$rejected -or [IO.File]::ReadAllText($raw) -ne 'foreign' -or @(Import-Csv $csv).Count) {throw 'Foreign file overwritten'}
    [IO.File]::Delete($raw)
    $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$set))
    if ((Get-ChildItem -LiteralPath $dataset -Directory).Count) {throw 'Staging directory leaked'}
    'Dataset export passed: folder isolation, CSV, JSON, overwrite, lock rollback, foreign files.'
    $logPath = [IO.Path]::Combine($dataset,'simulation.log')
    foreach ($errorCase in @($null,[ArgumentException]::new('Bad options'),[Exception]::new('Unexpected failure'))) {
        $result = $null
        if ($null -eq $errorCase) { $result = $set }
        $problem = $log.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$result,12.5,$errorCase,$runId))
        if ($problem) { throw $problem }
    }
    $report = [IO.File]::ReadAllText($logPath)
    foreach ($part in @('[WARNING] 1','[ERROR] 1','[SEVERE ERROR] 1','Bad options','Unexpected failure','Obstacle wall','Eye (1, 2, 4.6)', "Run ID: ")) {
        if (!$report.Contains($part)) {throw "Missing log detail $part"}
    }
    [IO.File]::WriteAllText($logPath,'foreign')
    if (!$log.Invoke($null,@($dataset,$loaded,'Test',$settings,$set,0.0,$null,$runId)) -or [IO.File]::ReadAllText($logPath) -ne 'foreign') {throw 'Foreign log modified'}
    'Simulation log severity, geometry diagnostics and safe append passed.'
    [IO.File]::WriteAllText($logPath,$report)
    Add-Type -TypeDefinition @"
public class SolverFolderAccess : System.Reflection.DispatchProxy
{
    public string Folder;
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        if (method.Name == "get_Iteration") return 0;
        if (method.Name != "SetData" || (int)arguments[0] != 1) throw new System.InvalidOperationException(method.Name);
        Folder = (string)arguments[1];
        return true;
    }
}
"@
    $out = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[SolverFolderAccess])
    $run = $a.GetType('Galago.Grasshopper.Components.VisibilitySolverComponent').GetMethod('LogRun',$instanceFlags)
    $memory = NewTestScene 'memory' 12
    $memory.GetType().GetProperty("Units").SetValue($memory,"Meters")
    $valid = [Galago.Core.Results.IsovistResultSet]::new()
    foreach ($dimension in 1..3) {
        foreach ($mode in 'Solver','Compact') {
            $solver = [Activator]::CreateInstance($a.GetType("Galago.Grasshopper.Components.Isovist${dimension}D${mode}Component"))
            $out.Folder = $null
            $run.Invoke($solver,@($out,$runId,$memory,$settings,$valid,1.0,$null,$null))
            if ($out.Folder) {throw 'Unsaved scene wrote files'}
            $source = $one
            $quickPath = $null
            if ($mode -eq 'Compact') { $source = $memory; $quickPath = $folder }
            $run.Invoke($solver,@($out,$runId,$source,$settings,$valid,1.0,$null,$quickPath))
            $key = $solver.InstanceGuid.ToString('N')
            if ($out.Folder -ne (Join-Path $folder "Results/$($solver.Name) - $key-0")) {throw "Folder mismatch for $($solver.Name)"}
            $restored = $read.Invoke($null,@($out.Folder,"Meters"))
            if ($restored.SceneName -ne $source.SceneName -or $restored.ScenePath -ne $folder) {throw "Solver snapshot round trip"}
            foreach ($file in "scene.json",'metrics.csv','rays.csv','results.json','simulation.log') {
                if (!(Test-Path -LiteralPath (Join-Path $out.Folder $file))) {throw "Missing $file"}
            }
        }
    }
    'All six Folder outputs and memory-only runs passed.'
    $two = NewTestScene 'Unknown' 31
    $write.Invoke($null,@($two,$root,'Meters')) > $null
    $json = [IO.File]::ReadAllText($path)
    foreach ($inputValue in @($json,$path,[IO.Path]::GetDirectoryName($path))) {
        if ($read.Invoke($null,@([string]$inputValue,'Meters')).Observers[0].SampledFov.Fov.Depth -ne 31) {throw 'Replacement failed'}
    }
    foreach ($inputValue in $dataset,$manifest,(Join-Path $dataset 'scene.json')) {
        $restored = $read.Invoke($null,@([string]$inputValue,'Meters'))
        if ($restored.ScenePath -ne $folder -or $restored.Observers[0].SampledFov.Fov.Depth -ne 15 -or
            $restored.Options.ObstacleClearance -ne 0.25) {throw 'Snapshot changed with project'}
    }
    $copy = Join-Path $root 'Detached'
    Copy-Item -LiteralPath $dataset -Destination $copy -Recurse
    $restored = $read.Invoke($null,@([string]$copy,'Meters'))
    if ($restored.ScenePath -ne $copy -or $restored.Observers[0].SampledFov.Fov.Depth -ne 15) {throw 'Detached snapshot failed'}
    $snapshot = Join-Path $copy 'scene.json'
    [IO.File]::WriteAllText($snapshot,'{"foreign":1}')
    $rejected = $false
    try { $save.Invoke($null,@([string]$copy,$loaded,'Isovist 2D',$settings,$set)) } catch { $rejected = $true }
    if (!$rejected -or [IO.File]::ReadAllText($snapshot) -ne '{"foreign":1}') {throw 'Foreign scene overwritten'}
    [IO.File]::Delete($snapshot)
    $rejected = $false
    try { $read.Invoke($null,@([string]$copy,'Meters')) } catch { $rejected = $_.Exception.Message -like '*No scene snapshot*' }
    if (!$rejected) {throw 'Missing scene not reported'}
    'Read JSON passed: solver snapshots, separate project updates, moved folders, missing and foreign scenes.'
    $other = NewTestScene 'مدرسه' 27
    $otherFile = $write.Invoke($null,@($other,$root,'Meters'))
    if ($otherFile -eq $path -or !(Test-Path -LiteralPath $path)) {throw 'Separate folders failed'}
    [IO.File]::WriteAllText($otherFile,'{"foreign":1}')
    $rejected = $false
    try { $write.Invoke($null,@($other,$root,'Meters')) } catch { $rejected = $true }
    if (!$rejected -or [IO.File]::ReadAllText($otherFile) -ne '{"foreign":1}') {throw 'Foreign file overwritten'}
    foreach ($bad in @('..','A/B','A:B')) {
        $rejected = $false
        try { $write.Invoke($null,@((NewTestScene $bad 5),$root,'Meters')) } catch { $rejected = $true }
        if (!$rejected) {throw 'Invalid folder accepted'}
    }
    foreach ($bad in @('{}',$json.Replace('Meters','Feet'),$json.Replace('"version": 1','"version": 9'))) {
        $rejected = $false
        try { $read.Invoke($null,@($bad,'Meters')) } catch { $rejected = $true }
        if (!$rejected) {throw 'Invalid document accepted'}
    }
    'Scene JSON passed: ports, round trip, overwrite, Unicode folders, foreign files, version and units.'
} finally {
    $target = [IO.Path]::GetFullPath($root)
    $parent = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../artifacts'))
    if ([IO.Path]::GetDirectoryName($target) -eq $parent -and [IO.Path]::GetFileName($target) -match '^test-[a-f0-9]{32}$' -and (Test-Path -LiteralPath $target)) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}

