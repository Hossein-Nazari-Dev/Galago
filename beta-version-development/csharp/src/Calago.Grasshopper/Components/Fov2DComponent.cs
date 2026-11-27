using Calago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class Fov2DComponent()
    : CalagoComponent("Horizontal FOV", "PlanFOV", "Create a horizontal 2D field of view made from radial rays.", "FOV", "fov_2d.png")
{
    public override Guid ComponentGuid => new("6F9A1AA0-C045-4C6D-8E81-A91AA72CB0B2");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddNumberParameter("View Angle (deg)", "Angle", "Field-of-view angle in degrees. Use 360 for full visibility.", GH_ParamAccess.item, 360.0);
        pManager.AddNumberParameter("Ray Spacing (deg)", "Step", "Requested angular spacing between rays in degrees. Smaller values increase precision and solve time.", GH_ParamAccess.item, 5.0);
        pManager.AddNumberParameter("View Distance", "D", "Maximum visibility distance for each ray.", GH_ParamAccess.item, 10.0);
        pManager.AddVectorParameter("Direction", "V", "XY heading of the fan; for 360 degrees it rotates the sampling pattern. Z does not tilt the analysis plane.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("FOV", "F", "Horizontal FOV object. Connect this to Point Observer or Observer Grid.", GH_ParamAccess.item);
        pManager.AddIntegerParameter("Ray Count", "Count", "Actual number of sampled directions.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Actual Ray Spacing (deg)", "Step", "Measured spacing of generated directions. In this beta, limited FOV spacing may exceed the requested value.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var angle = 360.0;
        var resolution = 5.0;
        var depth = 10.0;
        var direction = Vector3d.XAxis;
        da.GetData(0, ref angle);
        da.GetData(1, ref resolution);
        da.GetData(2, ref depth);
        da.GetData(3, ref direction);
        var fov = new Fov2D(angle, resolution, depth, direction);
        da.SetData(0, fov);
        da.SetData(1, fov.Directions.Count);
        da.SetData(2, fov.ActualResolution);
    }
}
