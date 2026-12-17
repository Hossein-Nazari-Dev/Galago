using Galago.Core.Fov;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public abstract class PovComponent(string name, string nickname, string description, string icon)
    : GalagoComponent(name, nickname, description, "0 FOV", icon)
{
    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new FovParameter(), "FOV", "FOV", "Connect to Sample FOV or Preview.", GH_ParamAccess.item);

    protected void SetFov(IGH_DataAccess da, Func<IFov> create)
    {
        try
        {
            da.SetData(0, new FovGoo(create()));
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
