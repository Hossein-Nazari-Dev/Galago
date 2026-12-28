using Galago.Core.Fov;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class SampleFovComponent()
    : GalagoComponent("Sample FOV", "SampleFOV", "Sample viewing directions for an observer and visibility solver.", "0 FOV", "sample_fov.png")
{
    public override Guid ComponentGuid => new("3CD9088E-5062-4A4E-A4D2-E55AE81B2F12");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new FovParameter(), "FOV", "FOV", "Connect a field of view to sample.", GH_ParamAccess.item);
        p.AddAngleParameter("Ray Spacing", "Resolution", "Requested angular spacing in radians. A single direction always produces one sample.", GH_ParamAccess.item, Math.PI / 36);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new SampledFovParameter(), "Sampled FOV", "Sampled", "Connect to Point Observer, Grid Observer or Preview.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        FovGoo? input = null;
        var spacing = Math.PI / 36;
        if (!da.GetData(0, ref input) || input?.Value is not { } fov || !da.GetData(1, ref spacing))
            return;

        try
        {
            var sampled = FovSampler.Sample(fov, AngleInput.ToRadians(Params.Input[1], spacing));
            da.SetData(0, new SampledFovGoo(sampled));
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
