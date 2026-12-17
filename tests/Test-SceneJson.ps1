param([string]$Rhino = 'C:/Program Files/Rhino 8')
$ErrorActionPreference = 'Stop'
foreach ($file in 'System/netcore/RhinoCommon','Plug-ins/Grasshopper/GH_IO','Plug-ins/Grasshopper/Grasshopper') {
    [Reflection.Assembly]::LoadFrom("$Rhino/$file.dll") > $null
}
$a = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../artifacts/Galago/Galago.gha'))
$scene = [Galago.Grasshopper.Components.EnvironmentComponent]::new()
$reader = [Galago.Grasshopper.Components.ReadJsonComponent]::new()
$open = [Galago.Grasshopper.Components.OpenDirectoryComponent]::new()
if (($scene.Params.Output.Name -join '|') -ne 'Scene|Folder' -or
    $open.Params.Input[0].GetType() -ne $scene.Params.Output[1].GetType()) {throw 'Folder wiring'}
$open.CreateAttributes()
$open.Attributes.PerformLayout()
if ($open.Attributes.Bounds.Width -lt 64) {throw 'Open button layout'}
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
public class RetainedResultAccess : System.Reflection.DispatchProxy
{
    public object[] Outputs = new object[2];
    protected override object Invoke(System.Reflection.MethodInfo method, object[] arguments)
    {
        if (method.Name == "get_Iteration") return 0;
        if (method.Name == "GetData") return false;
        if (method.Name == "SetData") {
            Outputs[(int)arguments[0]] = arguments[1];
            return true;
        }
        throw new System.InvalidOperationException("Unexpected access " + method.Name);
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
function CheckRetainedResult($solver, $set, $folder) {
    $instanceFlags = [Reflection.BindingFlags]'NonPublic,Instance'
    $base = [Galago.Grasshopper.Components.RetainedSolverComponent]
    $data = [Reflection.DispatchProxy]::Create([Grasshopper.Kernel.IGH_DataAccess],[RetainedResultAccess])
    $solver.CreateAttributes()
    $base.GetMethod('PublishResult',$instanceFlags).Invoke($solver,@($data,$set))
    $data.Outputs[0] = $null
    $solveSolver = $solver.GetType().GetMethod('SolveInstance',$instanceFlags)
    $solveSolver.Invoke($solver,@($data))
    if ($data.Outputs[0].Value -ne $set) { throw 'Run off lost the in-memory result' }
    $base.GetMethod('PublishSavedFolder',$instanceFlags).Invoke($solver,@($data,$folder))
    $archive = [GH_IO.Serialization.GH_LooseChunk]::new('Solver')
    [void]$solver.Write($archive)
    $reopened = [Activator]::CreateInstance($solver.GetType())
    $reopened.CreateAttributes()
    [void]$reopened.Read($archive)
    $data.Outputs[0] = $null
    $data.Outputs[1] = $null
    $solveSolver.Invoke($reopened,@($data))
    if ($data.Outputs[0].Value.Count -ne $set.Count -or $data.Outputs[1] -ne $folder) {
        throw 'Reopened solver did not publish its saved result with Run off'
    }
}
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
    if ($start.UseShellExecute -or $start.FileName -notlike '*\explorer.exe' -or
        $start.ArgumentList.Count -ne 1 -or $start.ArgumentList[0] -ne $folder) {throw 'Explorer arguments'}
    $instanceFlags = [Reflection.BindingFlags]'NonPublic,Instance'
    $openSolve = $open.GetType().GetMethod('SetFolder',$instanceFlags)
    $target = $open.GetType().GetField('folder',$instanceFlags)
    foreach ($value in $folder,$path,"$folder\missing",'relative',$folder) {
        $inputData = [Grasshopper.Kernel.Data.GH_Structure[Grasshopper.Kernel.Types.GH_String]]::new()
        $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new($value))
        $openSolve.Invoke($open,(,$inputData))
        if (($value -eq $folder) -ne ($target.GetValue($open) -eq $folder)) {throw "Unexpected target for $value"}
    }
    $inputData.Append([Grasshopper.Kernel.Types.GH_String]::new($root))
    $openSolve.Invoke($open,(,$inputData))
    if ($null -ne $target.GetValue($open)) {throw 'Ambiguous folder selection'}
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
    $save.Invoke($null,@($graphFolder,$loaded,'Visibility Graph',$settings,$graph))
    $restoredGraph = $reload.Invoke($null,@($graphFolder,'Visibility Graph'))
    if ($restoredGraph.Count -ne $graph.Count -or $restoredGraph.Graph.EdgeCount -ne $graph.Graph.EdgeCount) { throw 'Saved graph reload' }
    CheckRetainedResult ([Galago.Grasshopper.Components.VisibilityGraphComponent]::new()) $graph $graphFolder
    $graphManifest = Get-Content -LiteralPath (Join-Path $graphFolder 'results.json') -Raw | ConvertFrom-Json
    if ($graphManifest.graph.directed -or $graphManifest.graph.edges -ne 'edges.csv' -or
        !(Test-Path -LiteralPath (Join-Path $graphFolder 'edges.csv')) -or
        (Import-Csv -LiteralPath (Join-Path $graphFolder 'metrics.csv')).connectivity -ne '0' -or
        $read.Invoke($null,@($graphFolder,'Meters')).Observers.Count -ne 1) {throw 'Graph export and scene reload'}
    $dataset = $create.Invoke($null,@($folder,'Isovist 2D'))
    if ($dataset -ne (Join-Path $folder 'Results/Isovist 2D')) {throw 'Wrong dataset folder'}
    $csv = Join-Path $dataset 'metrics.csv'
    $raw = Join-Path $dataset 'rays.csv'
    $manifest = Join-Path $dataset 'results.json'
    $save.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$set))
    $restoredResult = $reload.Invoke($null,@($dataset,'Isovist 2D'))
    if ($restoredResult.Status -ne 'invalid' -or $restoredResult.Results[0].Rays[0].ObstacleId -ne 'wall' -or
        $restoredResult.Results[0].Rays[0].Distance -ne 0.0002) { throw 'Saved isovist reload' }
    CheckRetainedResult ([Galago.Grasshopper.Components.Isovist2DSolverComponent]::new()) $set $dataset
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
        $problem = $log.Invoke($null,@($dataset,$loaded,'Isovist 2D',$settings,$result,12.5,$errorCase))
        if ($problem) { throw $problem }
    }
    $report = [IO.File]::ReadAllText($logPath)
    foreach ($part in @('[WARNING] 1','[ERROR] 1','[SEVERE ERROR] 1','Bad options','Unexpected failure','Obstacle wall','Eye (1, 2, 4.6)')) {
        if (!$report.Contains($part)) {throw "Missing log detail $part"}
    }
    [IO.File]::WriteAllText($logPath,'foreign')
    if (!$log.Invoke($null,@($dataset,$loaded,'Test',$settings,$set,0.0,$null)) -or [IO.File]::ReadAllText($logPath) -ne 'foreign') {throw 'Foreign log modified'}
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
    foreach ($dimension in 1..3) {
        foreach ($mode in 'Solver','Compact') {
            $solver = [Activator]::CreateInstance($a.GetType("Galago.Grasshopper.Components.Isovist${dimension}D${mode}Component"))
            $out.Folder = $null
            $run.Invoke($solver,@($out,$memory,$settings,$set,1.0,$null,$null))
            if ($out.Folder) {throw 'Unsaved scene wrote files'}
            $source = $one
            $quickPath = $null
            if ($mode -eq 'Compact') { $source = $memory; $quickPath = $folder }
            $run.Invoke($solver,@($out,$source,$settings,$set,1.0,$null,$quickPath))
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

