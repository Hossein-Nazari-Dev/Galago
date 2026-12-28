using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class HorizontalPovComponent()
    : PovComponent("Horizontal FOV", "HorizontalFOV", "Define a horizontal field of view.", "fov_2d.png")
{
    public override Guid ComponentGuid => new("784AD5C2-DB30-4EE2-BA94-CDBF156A6C6A");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddVectorParameter("View Direction", "View Dir", "Heading projected onto world XY.", GH_ParamAccess.item, Vector3d.XAxis);
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
        p.AddAngleParameter("Angle", "Angle", "Horizontal opening in radians. A full turn is 2 pi.", GH_ParamAccess.item, Math.Tau);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var angle = Math.Tau;
        var range = 10.0;
        var direction = Vector3d.XAxis;
        if (da.GetData(0, ref direction) && da.GetData(1, ref range) && da.GetData(2, ref angle))
            SetFov(da, () => new Fov2D(AngleInput.ToRadians(Params.Input[2], angle), range, direction));
    }
}
