using Calago.Core.Fov;
using Calago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class PointObserverComponent()
    : CalagoComponent("Point Observer", "PObserver", "Create one observer with an eye point and field of view.", "Observer", "point_observer.png")
{
    public override Guid ComponentGuid => new("73C54E86-9304-4F7D-8EB1-6A4FD9E36BD6");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddPointParameter("Base Point", "P", "Observer location on the model or analysis plane.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Eye Offset Z", "Z", "Vertical offset added to the observer point to create the eye point.", GH_ParamAccess.item, 0.0);
        pManager.AddGenericParameter("FOV", "F", "FOV object that defines the observer's viewing rays.", GH_ParamAccess.item);
        pManager.AddTextParameter("Observer ID", "ID", "Optional stable id used to match results, metrics, and heatmap values.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Observer", "O", "Point observer object. Connect this to Visibility Scene. Quick Isovist 2D accepts eye points instead.", GH_ParamAccess.item);
        pManager.AddPointParameter("Eye Point", "Eye", "Computed eye point after applying eye height.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var point = Point3d.Unset;
        var eyeHeight = 0.0;
        object? fovObject = null;
        var observerId = "";
        if (!da.GetData(0, ref point))
            return;
        da.GetData(1, ref eyeHeight);
        da.GetData(2, ref fovObject);
        da.GetData(3, ref observerId);

        if (GrasshopperValue.Unwrap(fovObject) is not IFov fov)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "FOV input must come from the Galago Single Ray FOV or Horizontal FOV component.");
            return;
        }

        var observer = new PointObserver(point, eyeHeight, fov, string.IsNullOrWhiteSpace(observerId) ? null : observerId);
        da.SetData(0, observer);
        da.SetData(1, observer.Eye);
    }
}
