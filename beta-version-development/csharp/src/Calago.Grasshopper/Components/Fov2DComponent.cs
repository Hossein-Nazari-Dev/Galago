using Calago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class Fov2DComponent()
    : CalagoComponent("FOV 2D", "FOV2D", "Create a 2D field of view.", "Setup")
{
    public override Guid ComponentGuid => new("6F9A1AA0-C045-4C6D-8E81-A91AA72CB0B2");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddNumberParameter("Angle", "A", "Field of view angle in degrees.", GH_ParamAccess.item, 360.0);
        pManager.AddNumberParameter("Resolution", "R", "Ray angle step in degrees.", GH_ParamAccess.item, 5.0);
        pManager.AddNumberParameter("Depth", "D", "Ray depth.", GH_ParamAccess.item, 10.0);
        pManager.AddVectorParameter("Direction", "V", "Center direction for directional FOV.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("FOV", "F", "FOV object.", GH_ParamAccess.item);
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
        da.SetData(0, new Fov2D(angle, resolution, depth, direction));
    }
}
