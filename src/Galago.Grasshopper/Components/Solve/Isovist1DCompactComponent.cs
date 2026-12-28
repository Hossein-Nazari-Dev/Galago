using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class Isovist1DCompactComponent()
    : CompactSolverComponent("Quick Line of Sight", "QuickLOS", "Run ray visibility directly from eye points and obstacles.", "quick_line_of_sight.png", FovKind.OneDimensional)
{
    public override Guid ComponentGuid => new("95DA9E72-13FB-499B-A9CA-07CE388E87EE");

    protected override void RegisterViewInput(GH_InputParamManager p) =>
        p.AddVectorParameter("View Direction", "View Dir", "Direction shared by all eye points.", GH_ParamAccess.item, Vector3d.XAxis);

    protected override SampledFov? ReadSampledView(IGH_DataAccess da, double depth)
    {
        var direction = Vector3d.XAxis;
        return da.GetData(2, ref direction) ? FovSampler.Sample(new Fov1D(direction, depth), 1.0) : null;
    }
}
