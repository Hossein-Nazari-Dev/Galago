using System.Drawing;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Parameters;

public abstract class GalagoParameter<T>(string name, string description, string group, string icon)
    : GH_Param<T>(name, name, description, "Galago", group, GH_ParamAccess.item)
    where T : class, IGH_Goo
{
    public override GH_Exposure Exposure => GH_Exposure.hidden;

    protected override Bitmap? Icon => IconLoader.Load(icon);
}
