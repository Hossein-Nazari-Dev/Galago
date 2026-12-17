using System.Diagnostics;
using System.Windows.Forms;

namespace Galago.Grasshopper.Hub;

internal static class HubActions
{
    private const string ProjectUrl = "https://github.com/Hossein-Nazari-Dev/Galago";

    internal static void OpenProjectPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo(ProjectUrl) { UseShellExecute = true });
        }
        catch
        {
            Show("Could not open the browser.\n" + ProjectUrl);
        }
    }

    private static void Show(string text) =>
        MessageBox.Show(global::Grasshopper.Instances.DocumentEditor, text, "Galago HUB", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
