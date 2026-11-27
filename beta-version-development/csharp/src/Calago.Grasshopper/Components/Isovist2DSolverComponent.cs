using Calago.Core.Environment;
using Calago.Core.Solvers;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class Isovist2DSolverComponent()
    : CalagoComponent("Isovist 2D Solver", "Iso2D", "Solve 2D isovist visibility for a prepared environment.", "Solve", "isovist_2d_solver.png")
{
    public override Guid ComponentGuid => new("F71F760F-F09E-4969-8F28-C00C185E9C11");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Scene", "Scene", "Environment object containing Horizontal FOV observers and obstacles.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Tolerance", "T", "Intersection tolerance used for geometry tests.", GH_ParamAccess.item, 0.001);
        pManager.AddBooleanParameter("Run", "R", "Set true to run the solver. Keep false while editing heavy grids.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Stored results. Connect to Isovist Metrics, Isovist Geometry, Select Metric, or Inspect Results. Heatmap requires Select Metric output.", GH_ParamAccess.item);
        pManager.AddCurveParameter("Isovist Boundaries", "B", "Available sampled boundaries in result order; absent boundaries are omitted. Use Inspect Results to identify invalid observers.", GH_ParamAccess.list);
        pManager.AddLineParameter("Rays", "L", "Solved rays clipped by obstacles and FOV depth.", GH_ParamAccess.list);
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

        if (environment.Observers.Any(observer => observer.Fov?.Kind != Calago.Core.Fov.FovKind.TwoDimensional))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Isovist 2D Solver only accepts observers with Horizontal FOV.");
            return;
        }

        var solver = new IsovistSolver(environment, tolerance);
        da.SetData(0, solver.ResultSet);
        da.SetDataList(1, solver.ResultSet.Boundaries);
        da.SetDataList(2, solver.ResultSet.Rays);
    }
}
