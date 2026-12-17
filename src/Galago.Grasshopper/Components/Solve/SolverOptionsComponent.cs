using Galago.Core.Solvers;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class SolverOptionsComponent()
    : GalagoComponent("Solver Options", "SolverOptions", "Share intersection and refinement settings between visibility solvers.", "3 Solve", "param_scene.png")
{
    public override Guid ComponentGuid => new("5C512C27-A14A-4665-8DE8-B83A9C6EA959");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddBooleanParameter("Refine Boundary", "Refine", "Refine obstacle-adjacent boundary intervals in the 2D solvers.", GH_ParamAccess.item, false);
        p.AddNumberParameter("Intersection Tolerance", "Tolerance", "Tolerance for ray intersections and 2D boundary construction in model units. Scene validation uses 0.001.", GH_ParamAccess.item, 0.001);
        p.AddNumberParameter("Chord Error", "Chord", "Allowed midpoint-to-chord deviation in model units for 2D refinement.", GH_ParamAccess.item, 0.001);
        p.AddAngleParameter("Angular Threshold", "Threshold", "Stop subdividing at this angular interval in 2D refinement.", GH_ParamAccess.item, Math.PI / 180);
        p.AddBooleanParameter("Focus on Run", "Focus", "Center the active Grasshopper canvas on the solver before each solve while Run is on.", GH_ParamAccess.item, false);
        p[4].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new SolverOptionsParameter(), "Options", "Options", "Connect to any Galago visibility solver.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var tolerance = 0.001;
        var refine = false;
        var chord = 0.001;
        var threshold = Math.PI / 180;
        var focus = false;
        if (!da.GetData(0, ref refine) || !da.GetData(1, ref tolerance) ||
            !da.GetData(2, ref chord) || !da.GetData(3, ref threshold))
            return;
        da.GetData(4, ref focus);

        try
        {
            var options = new SolverOptions(tolerance, refine, chord, AngleInput.ToRadians(Params.Input[3], threshold));
            da.SetData(0, new SolverOptionsGoo(options) { FocusOnRun = focus });
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
