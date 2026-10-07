using Calago.Core.Environment;
using Calago.Core.Fov;
using Calago.Core.Observers;
using Calago.Core.Obstacles;
using Calago.Core.Solvers;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class Isovist2DCompactComponent()
    : CalagoComponent("Isovist 2D Compact", "Iso2D+", "Run a ready 2D isovist workflow with fewer inputs.", "Ready")
{
    public override Guid ComponentGuid => new("C563551C-5A97-42D1-A17D-A7E1F39956C2");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Observer Source", "O", "Points, point observers, or grid observers.", GH_ParamAccess.list);
        pManager.AddGenericParameter("Obstacles", "B", "Obstacle objects.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Angle", "A", "FOV angle in degrees.", GH_ParamAccess.item, 360.0);
        pManager.AddNumberParameter("Resolution", "R", "Angular resolution in degrees.", GH_ParamAccess.item, 5.0);
        pManager.AddNumberParameter("Depth", "D", "FOV depth.", GH_ParamAccess.item, 10.0);
        pManager.AddVectorParameter("Direction", "V", "FOV direction for non-360 angles.", GH_ParamAccess.item, Vector3d.XAxis);
        pManager.AddNumberParameter("Eye Height", "H", "Eye height for raw points or rebuilt observers.", GH_ParamAccess.item, 0.0);
        pManager.AddNumberParameter("Tolerance", "T", "Intersection tolerance.", GH_ParamAccess.item, 0.001);
        pManager.AddTextParameter("Environment Id", "ID", "Optional environment id.", GH_ParamAccess.item, "");
        pManager.AddBooleanParameter("Run", "Run", "Run solver.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Result set.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Environment", "E", "Generated environment.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Observers", "O", "Generated or reused observer sources.", GH_ParamAccess.list);
        pManager.AddCurveParameter("Boundaries", "B", "Isovist boundaries.", GH_ParamAccess.list);
        pManager.AddLineParameter("Rays", "L", "Solved rays.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var observerSources = new List<object>();
        var obstacleObjects = new List<object>();
        var angle = 360.0;
        var resolution = 5.0;
        var depth = 10.0;
        var direction = Vector3d.XAxis;
        var eyeHeight = 0.0;
        var tolerance = 0.001;
        var environmentId = "";
        var run = false;

        da.GetDataList(0, observerSources);
        da.GetDataList(1, obstacleObjects);
        da.GetData(2, ref angle);
        da.GetData(3, ref resolution);
        da.GetData(4, ref depth);
        da.GetData(5, ref direction);
        da.GetData(6, ref eyeHeight);
        da.GetData(7, ref tolerance);
        da.GetData(8, ref environmentId);
        da.GetData(9, ref run);
        if (!run)
            return;

        var fov = new Fov2D(angle, resolution, depth, direction);
        var observers = observerSources.Select(source => PrepareObserverSource(source, fov, eyeHeight)).ToList();
        var obstacles = obstacleObjects.OfType<Obstacle>().ToList();
        var environment = new CalagoEnvironment(observers, obstacles, string.IsNullOrWhiteSpace(environmentId) ? null : environmentId);
        var solver = new IsovistSolver(environment, tolerance);

        da.SetData(0, solver.ResultSet);
        da.SetData(1, environment);
        da.SetDataList(2, observers);
        da.SetDataList(3, solver.ResultSet.Boundaries);
        da.SetDataList(4, solver.ResultSet.Rays);
    }

    private static object PrepareObserverSource(object source, Fov2D fov, double eyeHeight)
    {
        return source switch
        {
            Point3d point => new PointObserver(point, eyeHeight, fov),
            GH_Point ghPoint => new PointObserver(ghPoint.Value, eyeHeight, fov),
            GridObserver grid when grid.Fov is null => new GridObserver(grid.Boundary, grid.Spacing, grid.EyeHeight, fov, grid.GridId),
            GridObserver grid => grid,
            PointObserver observer when observer.Fov is null => new PointObserver(observer.Position, eyeHeight, fov, observer.ObserverId, observer.ObserverSetId),
            PointObserver observer => observer,
            _ => throw new ArgumentException("Observer Source must contain points, point observers, or grid observers.")
        };
    }
}
