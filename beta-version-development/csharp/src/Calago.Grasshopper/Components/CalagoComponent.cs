using System.Drawing;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public abstract class CalagoComponent(string name, string nickname, string description, string subcategory)
    : GH_Component(name, nickname, description, "CALAGO", subcategory)
{
    protected override Bitmap? Icon => IconLoader.Load();
}
