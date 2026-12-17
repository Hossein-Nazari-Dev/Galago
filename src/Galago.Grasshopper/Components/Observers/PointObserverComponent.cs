using Galago.Grasshopper.Parameters;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class PointObserverComponent()
    : GalagoComponent("Point Observer", "PointObs", "Create one observer with an eye point and field of view.", "1 Observer", "point_observer.png")
{
    public override Guid ComponentGuid => new("73C54E86-9304-4F7D-8EB1-6A4FD9E36BD6");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddPointParameter("Base Point", "Point", "Observer location on the model or analysis plane.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Eye Offset Z", "Eye Z", "Vertical offset added to the observer point to create the eye point.", GH_ParamAccess.item, 0.0);
        pManager.AddParameter(new SampledFovParameter(), "Sampled FOV", "Sampled", "Connect Sample FOV to set the observer's viewing directions.", GH_ParamAccess.item);
        pManager.AddTextParameter("Observer ID", "ID", "Optional stable id used to match results, metrics, and heatmap values.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddParameter(new PointObserverParameter(), "Point Observer", "Observer", "Point observer object. Connect to Observer Sources in Visibility Scene or to Preview.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var point = Point3d.Unset;
        var eyeHeight = 0.0;
        object? sampledObject = null;
        var observerId = "";
        if (!da.GetData(0, ref point))
            return;
        da.GetData(1, ref eyeHeight);
        da.GetData(2, ref sampledObject);
        da.GetData(3, ref observerId);

        if (GrasshopperValue.Unwrap(sampledObject) is not SampledFov sampled)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Sample FOV to the Sampled FOV input.");
            return;
        }

        var observer = new PointObserver(point, eyeHeight, sampled, string.IsNullOrWhiteSpace(observerId) ? null : observerId);
        da.SetData(0, new PointObserverGoo(observer));
    }
}
