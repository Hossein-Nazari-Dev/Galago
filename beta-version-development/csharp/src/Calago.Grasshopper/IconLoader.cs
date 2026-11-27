using System.Drawing;
using System.Reflection;

namespace Calago.Grasshopper;

internal static class IconLoader
{
    public static Bitmap? Load(string fileName = "calago_icon_24.png")
    {
        var resourceName = $"Calago.Grasshopper.Assets.{fileName}";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream is not null)
            return new Bitmap(stream);

        var path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "assets", fileName);
        return File.Exists(path) ? new Bitmap(path) : null;
    }
}
