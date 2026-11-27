using System.Drawing;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public abstract class CalagoComponent(string name, string nickname, string description, string subcategory, string iconFileName = "calago_icon_24.png")
    : GH_Component(name, nickname, description, "Galago", subcategory)
{
    protected override Bitmap? Icon => IconLoader.Load(iconFileName);
}
