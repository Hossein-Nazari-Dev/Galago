using Calago.Core.Environment;
using Calago.Core.Solvers;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class Isovist2DSolverComponent()
    : CalagoComponent("Isovist 2D Solver", "Iso2D", "Solve 2D isovist results.", "Solve")
{
    public override Guid ComponentGuid => new("F71F760F-F09E-4969-8F28-C00C185E9C11");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Environment", "E", "Environment object.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Tolerance", "T", "Intersection tolerance.", GH_ParamAccess.item, 0.001);
        pManager.AddBooleanParameter("Run", "R", "Run solver.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Result set.", GH_ParamAccess.item);
        pManager.AddCurveParameter("Boundaries", "B", "Isovist boundaries.", GH_ParamAccess.list);
        pManager.AddLineParameter("Rays", "L", "Solved rays.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? environmentObject = null;
        var tolerance = 0.001;
        var run = false;
        if (!da.GetData(0, ref environmentObject) || environmentObject is not CalagoEnvironment environment)
            return;
        da.GetData(1, ref tolerance);
        da.GetData(2, ref run);
        if (!run)
            return;

        var solver = new IsovistSolver(environment, tolerance);
        da.SetData(0, solver.ResultSet);
        da.SetDataList(1, solver.ResultSet.Boundaries);
        da.SetDataList(2, solver.ResultSet.Rays);
    }
}
