using Galago.Core.Fov;
using Galago.Core.Observers;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class PathObserverComponent()
    : GalagoComponent("Path Observer", "PathObs", "Sample visibility along a curve and use a ribbon for Heatmap.", "1 Observer", "path_observer.png")
{
    public override Guid ComponentGuid => new("F70A8F23-A00E-48AA-A160-B62E6DE1AC9E");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddCurveParameter("Path", "Path", "Curve to sample by length.", GH_ParamAccess.item);
        p.AddNumberParameter("Eye Offset Z", "Eye Z", "Vertical offset from the curve in model units.", GH_ParamAccess.item, 0.0);
        p.AddParameter(new SampledFovParameter(), "Sampled FOV", "Sampled", "Connect Sample FOV.", GH_ParamAccess.item);
        p.AddNumberParameter("Station Spacing", "Spacing", "Maximum distance between station centers in model units.", GH_ParamAccess.item, 1.0);
        p.AddNumberParameter("Ribbon Width", "Width", "Display width of the heatmap ribbon in model units.", GH_ParamAccess.item, 0.5);
        p.AddBooleanParameter("Follow Path", "Follow Path", "Point directional fields of view along the path tangent.", GH_ParamAccess.item, true);
        p.AddTextParameter("Path ID", "ID", "Stable prefix for observer IDs.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new CellObserverSourceParameter(), "Observer", "Observer", "Path observer source. Connect to Observer Sources in Scene or Preview.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Curve? path = null;
        object? fov = null;
        var spacing = 1.0;
        var width = 0.5;
        var offset = 0.0;
        var follow = true;
        var id = "";
        if (!da.GetData(0, ref path) || path is null || !da.GetData(2, ref fov)
            || GrasshopperValue.Unwrap(fov) is not SampledFov sample) return;
        da.GetData(1, ref offset);
        da.GetData(3, ref spacing);
        da.GetData(4, ref width);
        da.GetData(5, ref follow);
        da.GetData(6, ref id);
        try { da.SetData(0, new CellObserverSourceGoo(new PathObserver(path, spacing, width, offset, sample, follow, id))); }
        catch (ArgumentException error) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message); }
    }
}
