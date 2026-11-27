using Calago.Core.Environment;
using Calago.Core.Fov;
using Calago.Core.Solvers;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class Isovist1DSolverComponent()
    : CalagoComponent("Ray Visibility Solver", "RaySolve", "Solve one-direction line-of-sight visibility for Single Ray FOV observers.", "Solve", "fov_1d.png")
{
    public override Guid ComponentGuid => new("AE405D56-6292-4301-B54E-B6280BF0E9A6");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Scene", "Scene", "Environment object containing Single Ray FOV observers and obstacles.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Tolerance", "T", "Intersection tolerance used for geometry tests.", GH_ParamAccess.item, 0.001);
        pManager.AddBooleanParameter("Run", "R", "Set true to run the solver.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "IsovistResultSet object for 1D line-of-sight results.", GH_ParamAccess.item);
        pManager.AddLineParameter("Rays", "L", "Solved line-of-sight rays clipped by obstacles and FOV depth.", GH_ParamAccess.list);
        pManager.AddPointParameter("End Points", "E", "End point of every solved ray.", GH_ParamAccess.list);
        pManager.AddPointParameter("Hit Points", "H", "Obstacle intersection points. Rays without a hit are omitted; use Isovist Geometry for per-observer branches.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? environmentObject = null;
        var tolerance = 0.001;
        var run = false;
        if (!da.GetData(0, ref environmentObject) || GrasshopperValue.Unwrap(environmentObject) is not CalagoEnvironment environment)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Scene input must come from the Galago Visibility Scene component.");
            return;
        }
        da.GetData(1, ref tolerance);
        da.GetData(2, ref run);
        if (!run)
            return;

        if (environment.Observers.Any(observer => observer.Fov?.Kind != FovKind.OneDimensional))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Ray Visibility Solver only accepts observers with Single Ray FOV.");
            return;
        }

        var solver = new IsovistSolver(environment, tolerance);
        da.SetData(0, solver.ResultSet);
        da.SetDataList(1, solver.ResultSet.Rays);
        da.SetDataList(2, solver.ResultSet.Results.SelectMany(result => result.Rays.Select(ray => ray.EndPoint)));
        da.SetDataList(3, solver.ResultSet.Results.SelectMany(result => result.Rays.Where(ray => ray.HitPoint is not null).Select(ray => ray.HitPoint!.Value)));
    }
}
