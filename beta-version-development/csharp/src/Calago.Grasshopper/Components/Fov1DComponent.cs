using Calago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class Fov1DComponent()
    : CalagoComponent("Single Ray FOV", "RayFOV", "Create a single viewing ray for line-of-sight style analysis.", "FOV", "fov_1d.png")
{
    public override Guid ComponentGuid => new("9714479C-5C27-4B00-91E0-546D60E02C7D");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddVectorParameter("Direction", "V", "Viewing direction in 3D. The vector is normalized automatically.", GH_ParamAccess.item, Vector3d.XAxis);
        pManager.AddNumberParameter("View Distance", "D", "Maximum visibility distance for the ray.", GH_ParamAccess.item, 10.0);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("FOV", "F", "Single Ray FOV object. Connect this to Point Observer or Observer Grid.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var direction = Vector3d.XAxis;
        var depth = 10.0;
        da.GetData(0, ref direction);
        da.GetData(1, ref depth);
        da.SetData(0, new Fov1D(direction, depth));
    }
}
