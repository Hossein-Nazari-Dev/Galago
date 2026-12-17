using System.Drawing;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract class GalagoComponent(string name, string nickname, string description, string subcategory, string iconFileName = "galago.png")
    : GH_Component(name, nickname, description, "Galago", subcategory)
{
    protected override Bitmap? Icon => IconLoader.Load(iconFileName);
}
