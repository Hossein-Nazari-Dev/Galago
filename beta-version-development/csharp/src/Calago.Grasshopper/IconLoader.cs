using System.Drawing;
using System.Reflection;

namespace Calago.Grasshopper;

internal static class IconLoader
{
    public static Bitmap? Load()
    {
        var path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "assets", "calago_icon_24.png");
        return File.Exists(path) ? new Bitmap(path) : null;
    }
}
