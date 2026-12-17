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
    protected sealed override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddPointParameter("Eye Points", "Eyes", "One observer per eye point.", GH_ParamAccess.list);
        p.AddGeometryParameter("Obstacle Geometry", "Obstacles", "Blocking Brep, Mesh, Surface, or Extrusion geometry.", GH_ParamAccess.list);
        p[1].Optional = true;
        RegisterViewInput(p);
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
        RegisterOptionsAndRun(p, 4);
        p.AddTextParameter("Path", "Path", "Optional absolute project folder. Supply a path to save under Results on Run. Blank disables saving.", GH_ParamAccess.item);
        p[6].Optional = true;
    }

    protected abstract void RegisterViewInput(GH_InputParamManager p);
    protected abstract SampledFov? ReadSampledView(IGH_DataAccess da, double depth);

    protected sealed override void SolveInstance(IGH_DataAccess da)
    {
        if (!TryReadOptionsAndRun(da, 4, out var options))
            return;

        var points = new List<Point3d>();
        var geometries = new List<GeometryBase>();
        var depth = 10.0;
        if (!da.GetDataList(0, points) || !da.GetData(3, ref depth))
            return;
        da.GetDataList(1, geometries);

        try
        {
            FocusBeforeSolve();
            var sampled = ReadSampledView(da, depth);
            if (sampled is null)
                return;

            var observers = points.Select((point, index) =>
                (object)new PointObserver(point, 0, sampled, $"compact_{index:000}"));
            var obstacles = geometries.Select((geometry, index) => (Geometry: geometry, Index: index))
                .Where(item => Obstacle.SupportsGeometry(item.Geometry))
                .Select(item => new Obstacle(item.Geometry, $"compact_obstacle_{item.Index:000}", "obstacle"))
                .ToList();
            var skipped = geometries.Count - obstacles.Count;
            if (skipped > 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    $"Skipped {skipped} obstacle item(s). Supply Brep, Mesh, Surface, or Extrusion geometry.");

            var path = "";
            da.GetData(6, ref path);
            var scene = new GalagoEnvironment(observers, obstacles);
            if (!string.IsNullOrWhiteSpace(path)) scene.Units = Rhino.RhinoDoc.ActiveDoc?.ModelUnitSystem.ToString();
            SolveScene(da, scene, options, path);
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
