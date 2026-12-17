using System.Diagnostics;
using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Obstacles;
using Galago.Core.Observers;
using Galago.Core.Solvers;
using Galago.Grasshopper.Parameters;
using Galago.Grasshopper.Scenes;
using Grasshopper.Kernel;
using Rhino;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public abstract class GraphSolverComponent(string name, string nickname, string description, string icon)
    : RetainedSolverComponent(name, nickname, description, icon)
{
    protected sealed override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddParameter(new ResultsParameter(), "Results", "Results", "Graph Results for Result Geometry, Result Metrics, and Inspect Results.", GH_ParamAccess.item);
        p.AddTextParameter("Folder", "Folder", "Saved graph folder for Read JSON or Open Directory.", GH_ParamAccess.item);
    }

    protected void SolveGraph(IGH_DataAccess da, GalagoEnvironment scene, bool directed, double? depth, double tolerance, string? path = null)
    {
        RunToggleComponent.ResetAfterSolution(Params.Input.Single(port => port.Name == "Run"));
        var watch = Stopwatch.StartNew();
        var options = new SolverOptions(intersectionTolerance: tolerance);
        var results = VisibilityGraphSolver.Solve(scene, directed, depth, tolerance);
        var milliseconds = watch.Elapsed.TotalMilliseconds;
        Message = $"{results.Count} nodes / {results.Graph!.EdgeCount} edges";
        if (results.Count == 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No valid observers to solve.");
        foreach (var warning in scene.ClearanceWarnings)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
        PublishResult(da, results);
        var root = scene.ScenePath ?? path;
        if (string.IsNullOrWhiteSpace(root)) return;
        try
        {
            scene.Units ??= RhinoDoc.ActiveDoc?.ModelUnitSystem.ToString();
            var folder = CreateResultFolder(root, Name, da.Iteration);
            var problem = SimulationLog.Append(folder, scene, Name, options, results, milliseconds, null);
            if (problem is not null) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, problem);
            ResultFiles.Save(folder, scene, Name, options, results);
            PublishSavedFolder(da, folder);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Cannot save graph files. {error.Message}");
        }
    }

    protected bool IsRunning(IGH_DataAccess da, int index)
    {
        var previous = PublishPrevious(da);
        if (previous is not null) Message = "Last result";
        var run = false;
        return da.GetData(index, ref run) && run;
    }
}

public sealed class VisibilityGraphComponent()
    : GraphSolverComponent("Visibility Graph", "Graph", "Solve direct visibility links between observers in a scene.", "isovist_2d_solver.png")
{
    public override Guid ComponentGuid => new("0e4b706d-5833-4f69-8494-4a2d13198bde");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect point and grid observers through Visibility Scene.", GH_ParamAccess.item);
        p.AddBooleanParameter("Directed", "Directed", "Filter each outgoing connection by the source observer's FOV and View Depth.", GH_ParamAccess.item, false);
        p.AddNumberParameter("View Depth", "Depth", "Optional maximum length of an edge in model units. Applies in both modes.", GH_ParamAccess.item);
        p[2].Optional = true;
        p.AddNumberParameter("Intersection Tolerance", "Intersect Tol", "Tolerance in model units for Brep intersection and single-direction alignment.", GH_ParamAccess.item, 0.001);
        p.AddBooleanParameter("Run", "Run", "Set true to solve the graph.", GH_ParamAccess.item, false);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Message = "";
        if (!IsRunning(da, 4)) return;
        SceneGoo? input = null;
        if (!da.GetData(0, ref input) || input?.Value is not { } scene) return;
        var directed = false;
        var depth = 0.0;
        var tolerance = 0.001;
        da.GetData(1, ref directed);
        var hasDepth = da.GetData(2, ref depth);
        da.GetData(3, ref tolerance);
        try { SolveGraph(da, scene, directed, hasDepth ? depth : null, tolerance); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}

public sealed class QuickVisibilityGraphComponent()
    : GraphSolverComponent("Quick Visibility Graph", "QuickGraph", "Build an undirected visibility graph on a grid.", "isovist_2d_compact.png")
{
    public override Guid ComponentGuid => new("c7f89207-72cb-43c2-b1d9-912ff35d9573");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddCurveParameter("Boundary", "Boundary", "Closed planar boundary of the observer grid.", GH_ParamAccess.item);
        p.AddNumberParameter("Grid Spacing", "Spacing", "Grid spacing in model units.", GH_ParamAccess.item, 1.0);
        p.AddNumberParameter("Eye Offset Z", "Eye Z", "Eye height above the grid along world Z.", GH_ParamAccess.item, 1.6);
        p.AddGenericParameter("Obstacles", "Obstacles", "Optional Galago obstacles, Breps, meshes, surfaces, or extrusions.", GH_ParamAccess.list);
        p[3].Optional = true;
        p.AddNumberParameter("View Depth", "Depth", "Optional maximum distance between linked eyes in model units.", GH_ParamAccess.item);
        p[4].Optional = true;
        p.AddParameter(new SceneOptionsParameter(), "Options", "Scene Opts", "Optional Scene Options for obstacle and boundary clearance.", GH_ParamAccess.item);
        p[5].Optional = true;
        p.AddBooleanParameter("Run", "Run", "Set true to solve the graph.", GH_ParamAccess.item, false);
        p.AddTextParameter("Path", "Path", "Optional project folder for graph export.", GH_ParamAccess.item);
        p[7].Optional = true;
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Message = "";
        if (!IsRunning(da, 6)) return;
        Curve? boundary = null;
        var spacing = 1.0;
        var height = 1.6;
        if (!da.GetData(0, ref boundary) || boundary is null || !da.GetData(1, ref spacing) || !da.GetData(2, ref height)) return;

        var inputs = new List<object>();
        da.GetDataList(3, inputs);
        var depth = 0.0;
        var hasDepth = da.GetData(4, ref depth);
        SceneOptionsGoo? options = null;
        da.GetData(5, ref options);
        var path = "";
        da.GetData(7, ref path);

        try
        {
            var obstacles = inputs.Select((value, i) => GrasshopperValue.Unwrap(value) switch
            {
                Obstacle obstacle => obstacle,
                GeometryBase geometry =>
                    new Obstacle(geometry, $"graph_obstacle_{i:000}", "obstacle"),
                _ => throw new ArgumentException("Obstacles accepts Galago obstacles, Breps, meshes, extrusions, or surfaces.")
            }).ToArray();
            // The snapshot includes a full-turn FOV for reopening the generated grid in a Scene.
            var snapshotDepth = hasDepth ? depth : Math.Max(1.0, boundary.GetBoundingBox(true).Diagonal.Length);
            var view = FovSampler.Sample(new Fov2D(Math.Tau, snapshotDepth, Vector3d.XAxis), Math.PI / 2);
            var grid = new GridObserver(boundary, spacing, height, view, "quick_graph");
            var scene = new GalagoEnvironment([grid], obstacles, "Quick Visibility Graph", options?.Value);
            SolveGraph(da, scene, false, hasDepth ? depth : null, 0.001, path);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
