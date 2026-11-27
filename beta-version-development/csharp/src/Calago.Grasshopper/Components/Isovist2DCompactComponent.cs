using Calago.Core.Environment;
using Calago.Core.Fov;
using Calago.Core.Observers;
using Calago.Core.Obstacles;
using Calago.Core.Solvers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class Isovist2DCompactComponent()
    : CalagoComponent("Quick Isovist 2D", "QuickIso", "Run a ready 2D isovist workflow with fewer inputs.", "Compact", "isovist_2d_compact.png")
{
    public override Guid ComponentGuid => new("C563551C-5A97-42D1-A17D-A7E1F39956C2");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddPointParameter("Eye Points", "Eyes", "Observer eye points. Each point is solved as one 360-degree 2D isovist.", GH_ParamAccess.list);
        pManager.AddGeometryParameter("Obstacle Geometry", "G", "Blocking Brep or Mesh geometry. Use typed obstacle components when you need semantic hit counts.", GH_ParamAccess.list);
        pManager[1].Optional = true;
        pManager.AddNumberParameter("Ray Spacing (deg)", "Step", "Requested angular spacing between rays in degrees.", GH_ParamAccess.item, 5.0);
        pManager.AddNumberParameter("View Distance", "D", "Maximum visibility distance for each ray.", GH_ParamAccess.item, 10.0);
        pManager.AddNumberParameter("Tolerance", "T", "Intersection tolerance used by the internal 2D solver.", GH_ParamAccess.item, 0.001);
        pManager.AddBooleanParameter("Run", "Run", "Set true to solve. Keep false while editing heavy inputs.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Standard IsovistResultSet object. It is compatible with the same result readers as the advanced workflow.", GH_ParamAccess.item);
        pManager.AddCurveParameter("Isovist Boundaries", "B", "Available sampled boundaries in result order; absent boundaries are omitted. Use Inspect Results to identify invalid observers.", GH_ParamAccess.list);
        pManager.AddLineParameter("Rays", "L", "Solved rays clipped by obstacles and FOV depth.", GH_ParamAccess.list);
        pManager.AddPointParameter("End Points", "E", "End point of every solved ray.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var points = new List<Point3d>();
        var geometries = new List<GeometryBase>();
        var resolution = 5.0;
        var depth = 10.0;
        var tolerance = 0.001;
        var run = false;

        da.GetDataList(0, points);
        da.GetDataList(1, geometries);
        da.GetData(2, ref resolution);
        da.GetData(3, ref depth);
        da.GetData(4, ref tolerance);
        da.GetData(5, ref run);
        if (!run)
            return;

        var fov = new Fov2D(360.0, resolution, depth);
        var observers = points
            .Select((point, index) => new PointObserver(point, 0.0, fov, $"compact_{index:000}"))
            .Cast<object>()
            .ToList();
        var supportedGeometries = geometries
            .Where(geometry => geometry is Brep or Mesh)
            .ToList();
        var skippedCount = geometries.Count - supportedGeometries.Count;
        if (skippedCount > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Skipped {skippedCount} obstacle item(s). Compact 2D accepts Brep and Mesh geometry only.");

        var obstacles = supportedGeometries
            .Select((geometry, index) => new Obstacle(geometry, $"compact_obstacle_{index:000}", "obstacle"))
            .ToList();
        var environment = new CalagoEnvironment(observers, obstacles);
        var solver = new IsovistSolver(environment, tolerance);

        da.SetData(0, solver.ResultSet);
        da.SetDataList(1, solver.ResultSet.Boundaries);
        da.SetDataList(2, solver.ResultSet.Rays);
        da.SetDataList(3, solver.ResultSet.Results.SelectMany(result => result.Rays.Select(ray => ray.EndPoint)));
    }
}
