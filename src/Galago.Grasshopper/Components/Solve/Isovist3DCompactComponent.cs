using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class Isovist3DCompactComponent()
    : CompactSolverComponent("Quick Isovist 3D", "QuickIso3D", "Run sphere visibility directly from eye points and obstacles.", "isovist_3d_compact.png", FovKind.ThreeDimensional)
{
    public override Guid ComponentGuid => new("78A98220-6420-4F07-8D47-AAF39C27FC25");

    protected override void RegisterViewInput(GH_InputParamManager p)
    {
        p.AddAngleParameter("Ray Spacing", "Resolution", "Angular spacing for sphere sampling.", GH_ParamAccess.item, Math.PI / 12);
    }

    protected override SampledFov? ReadSampledView(IGH_DataAccess da, double depth)
    {
        var spacing = Math.PI / 12;
        return da.GetData(2, ref spacing)
            ? FovSampler.Sample(new SpatialPov(Math.Tau, Math.PI, depth, Vector3d.XAxis, Vector3d.ZAxis), AngleInput.ToRadians(Params.Input[2], spacing))
            : null;
    }
}
