using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class ConePovComponent()
    : PovComponent("Cone FOV", "ConeFOV", "Define rotationally symmetric vision around a direction.", "cone_fov.png")
{
    public override Guid ComponentGuid => new("EC3EFF34-6DB4-45C9-A821-A6C8CE66EB82");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddVectorParameter("View Direction", "View Dir", "Axis of the viewing cone.", GH_ParamAccess.item, Vector3d.XAxis);
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
        p.AddAngleParameter("Half Angle", "Half Angle", "Angular distance from View Direction to the viewing boundary. A half turn covers the full sphere.", GH_ParamAccess.item, Math.PI / 4);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var angle = Math.PI / 4;
        var direction = Vector3d.XAxis;
        var depth = 10.0;
        if (da.GetData(0, ref direction) && da.GetData(1, ref depth) && da.GetData(2, ref angle))
            SetFov(da, () => new ConePov(AngleInput.ToRadians(Params.Input[2], angle), depth, direction));
    }
}
