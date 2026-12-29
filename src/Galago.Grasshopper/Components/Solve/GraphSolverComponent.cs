using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Obstacles;
using Galago.Core.Observers;
using Galago.Core.Solvers;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public abstract class GraphSolverComponent(string name, string nickname, string description, string icon)
    : VisibilitySolverComponent(name, nickname, description, icon, kind: null)
{
    protected string SolveGraph(IGH_DataAccess da, Guid runId, GalagoEnvironment scene, bool directed, double? depth,
        double tolerance, string? path = null)
    {
        var options = new SolverOptions(intersectionTolerance: tolerance);
        return SolveScene(da, runId, scene, options, path, progress => VisibilityGraphSolver.Solve(scene, directed, depth, tolerance, progress));
    }
}

public sealed class VisibilityGraphComponent()
    : GraphSolverComponent("Visibility Graph", "Graph", "Solve direct visibility links between observers in a scene.", "visibility_graph.png")
{
    public override Guid ComponentGuid => new("0e4b706d-5833-4f69-8494-4a2d13198bde");
    protected override bool ShowPanel => true;
    protected override int RunInputIndex => 2;

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect Scene. Run saves results under the scene folder when available.", GH_ParamAccess.item);
        p[0].Optional = true;
        RegisterOptionsAndRun(p, 1);
    }

    protected override string SolveRun(IGH_DataAccess da, ref Guid runId)
    {
        SceneGoo? input = null;
        da.GetData(0, ref input);
        if (input?.Value is not { } scene)
            throw new ArgumentException("Connect a Galago Scene.");
        Plot = new SolverPlot(scene.ObserverSources, Plot);
        var options = ReadOptions(da, 1, out var supplied);
        return RunWithPanel(da, ref runId, scene, new SolverOptions(intersectionTolerance: options.IntersectionTolerance),
            supplied?.Interactive ?? true, supplied?.GraphDirected ?? false, supplied?.GraphViewDepth);
    }
}

public sealed class QuickVisibilityGraphComponent()
    : GraphSolverComponent("Quick Visibility Graph", "QuickGraph", "Build an undirected visibility graph on a grid.", "quick_visibility_graph.png")
{
    public override Guid ComponentGuid => new("c7f89207-72cb-43c2-b1d9-912ff35d9573");
    protected override int RunInputIndex => 6;

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddCurveParameter("Boundary", "Boundary", "Closed planar boundary of the observer grid.", GH_ParamAccess.item);
        p[0].Optional = true;
        p.AddGenericParameter("Obstacles", "Obstacles", "Optional Galago obstacles, Breps, meshes, surfaces, or extrusions.", GH_ParamAccess.list);
        p[1].Optional = true;
        p.AddNumberParameter("Grid Spacing", "Spacing", "Grid spacing in model units.", GH_ParamAccess.item, 1.0);
        p[2].Optional = true;
        p.AddNumberParameter("Eye Offset Z", "Eye Z", "Eye height above the grid along world Z.", GH_ParamAccess.item, 1.6);
        p[3].Optional = true;
        p.AddNumberParameter("View Depth", "Depth", "Optional maximum distance between linked eyes in model units.", GH_ParamAccess.item);
        p[4].Optional = true;
        p.AddParameter(new SceneOptionsParameter(), "Options", "Scene Opts", "Optional Scene Options for obstacle and boundary clearance.", GH_ParamAccess.item);
        p[5].Optional = true;
        p.AddBooleanParameter("Run", "Run", "Set true to solve the graph.", GH_ParamAccess.item, false);
        p.AddTextParameter("Path", "Path", "Optional project folder for graph export.", GH_ParamAccess.item);
        p[7].Optional = true;
    }

    protected override string SolveRun(IGH_DataAccess da, ref Guid runId)
    {
        Curve? boundary = null;
        var spacing = 1.0;
        var height = 1.6;
        if (!da.GetData(0, ref boundary) || boundary is null || !da.GetData(2, ref spacing) || !da.GetData(3, ref height))
            throw new ArgumentException("Provide a grid Boundary, Grid Spacing and Eye Offset Z.");

        var inputs = new List<object>();
        da.GetDataList(1, inputs);
        var depth = 0.0;
        var hasDepth = da.GetData(4, ref depth);
        SceneOptionsGoo? options = null;
        if ((!da.GetData(5, ref options) || options?.Value is null) && Params.Input[5].SourceCount > 0)
            throw new ArgumentException("Connect valid Scene Options or disconnect the input.");
        var path = "";
        da.GetData(7, ref path);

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
        return SolveGraph(da, runId, scene, false, hasDepth ? depth : null, 0.001, path);
    }
}
