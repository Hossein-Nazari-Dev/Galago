using Galago.Core.Fov;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class Isovist2DCompactComponent()
    : CompactSolverComponent("Quick Isovist 2D", "QuickIso2D", "Run horizontal visibility directly from eye points and obstacles.", "isovist_2d_compact.png", FovKind.TwoDimensional)
{
    public override Guid ComponentGuid => new("C563551C-5A97-42D1-A17D-A7E1F39956C2");

    protected override void RegisterViewInput(GH_InputParamManager p)
    {
        p.AddAngleParameter("Ray Spacing", "Resolution", "Angular spacing for horizontal sampling.", GH_ParamAccess.item, 5.0);
        ((Param_Number)p[2]).UseDegrees = true;
    }

    protected override SampledFov? ReadSampledView(IGH_DataAccess da, double depth)
    {
        var spacing = 5.0;
        return da.GetData(2, ref spacing)
            ? FovSampler.Sample(new Fov2D(Math.Tau, depth, Vector3d.XAxis), AngleInput.ToRadians(Params.Input[2], spacing))
            : null;
    }
}
