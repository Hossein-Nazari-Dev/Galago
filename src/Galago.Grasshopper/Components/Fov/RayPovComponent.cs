using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class RayPovComponent()
    : PovComponent("Single Direction FOV", "SingleDirFOV", "Define a single viewing ray in 3D.", "fov_1d.png")
{
    public override Guid ComponentGuid => new("918F24E2-DBE2-4082-B171-B61D0003B78A");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddVectorParameter("View Direction", "View Dir", "Direction of the viewing ray.", GH_ParamAccess.item, Vector3d.XAxis);
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var direction = Vector3d.XAxis;
        var range = 10.0;
        if (da.GetData(0, ref direction) && da.GetData(1, ref range))
            SetFov(da, () => new Fov1D(direction, range));
    }
}
