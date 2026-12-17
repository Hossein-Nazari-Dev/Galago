using System.Drawing;
using System.Reflection;

namespace Galago.Grasshopper;

internal static class IconLoader
{
    public static Bitmap? Load(string fileName = "galago.png")
    {
        var resourceName = $"Galago.Grasshopper.Assets.{fileName}";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream is null)
            return null;

        using var bitmap = new Bitmap(stream);
        return new Bitmap(bitmap);
    }
}
