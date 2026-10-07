using Calago.Core.Fov;
using Calago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class PointObserverComponent()
    : CalagoComponent("Point Observer", "PObserver", "Create one observer.", "Setup")
{
    public override Guid ComponentGuid => new("73C54E86-9304-4F7D-8EB1-6A4FD9E36BD6");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddPointParameter("Point", "P", "Observer point.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Eye Height", "H", "Eye height.", GH_ParamAccess.item, 0.0);
        pManager.AddGenericParameter("FOV", "F", "FOV object.", GH_ParamAccess.item);
        pManager.AddTextParameter("Observer Id", "ID", "Optional observer id.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Observer", "O", "Observer object.", GH_ParamAccess.item);
        pManager.AddPointParameter("Eye", "E", "Eye point.", GH_ParamAccess.item);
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

        var observer = new PointObserver(point, eyeHeight, fovObject as IFov, string.IsNullOrWhiteSpace(observerId) ? null : observerId);
        da.SetData(0, observer);
        da.SetData(1, observer.Eye);
    }
}
