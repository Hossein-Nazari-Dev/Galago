using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Obstacles;
using Galago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public abstract class CompactSolverComponent(string name, string nickname, string description, string icon,
    FovKind kind) : VisibilitySolverComponent(name, nickname, description, icon, kind)
{
    protected sealed override int RunInputIndex => 5;

    protected sealed override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddPointParameter("Eye Points", "Eyes", "One observer per eye point.", GH_ParamAccess.list);
        p[0].Optional = true;
        p.AddGeometryParameter("Obstacle Geometry", "Obstacles", "Blocking Brep, Mesh, Surface, or Extrusion geometry.", GH_ParamAccess.list);
        p[1].Optional = true;
        RegisterViewInput(p);
        p[2].Optional = true;
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
        p[3].Optional = true;
        RegisterOptionsAndRun(p, 4);
        p.AddTextParameter("Path", "Path", "Optional absolute project folder. Supply a path to save under Results on Run. Blank disables saving.", GH_ParamAccess.item);
        p[6].Optional = true;
    }

    protected abstract void RegisterViewInput(GH_InputParamManager p);
    protected abstract SampledFov? ReadSampledView(IGH_DataAccess da, double depth);

    protected sealed override string SolveRun(IGH_DataAccess da, ref Guid runId)
    {
        var points = new List<Point3d>();
        var geometries = new List<GeometryBase>();
        var depth = 10.0;
        if (!da.GetDataList(0, points) || points.Count == 0 || !da.GetData(3, ref depth))
            throw new ArgumentException("Provide at least one Eye Point and a View Depth.");
        da.GetDataList(1, geometries);

        var options = ReadOptions(da, 4, out _);
        FocusBeforeSolve();
        var sampled = ReadSampledView(da, depth)
            ?? throw new ArgumentException("Provide a valid view direction or ray spacing.");
        var observers = points.Select((point, index) =>
            (object)new PointObserver(point, 0, sampled, $"compact_{index:000}"));
        if (geometries.Any(geometry => !Obstacle.SupportsGeometry(geometry)))
            throw new ArgumentException("Supply Brep, Mesh, Surface, or Extrusion obstacle geometry.");
        var obstacles = geometries.Select((geometry, index) =>
            new Obstacle(geometry, $"compact_obstacle_{index:000}", "obstacle"));
        var path = "";
        da.GetData(6, ref path);
        var scene = new GalagoEnvironment(observers, obstacles);
        if (!string.IsNullOrWhiteSpace(path)) scene.Units = Rhino.RhinoDoc.ActiveDoc?.ModelUnitSystem.ToString();
        return SolveScene(da, runId, scene, options, path);
    }
}
