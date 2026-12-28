using System.Diagnostics;
using System.Windows.Forms;

namespace Galago.Grasshopper.Hub;

internal static class HubActions
{
    private const string ProjectUrl = "https://github.com/Hossein-Nazari-Dev/Galago";
    private const string SamplesUrl = ProjectUrl + "/tree/main/samples";

    internal static void OpenProjectPage() => Open(ProjectUrl);
    internal static void OpenSampleFiles() => Open(SamplesUrl);

    private static void Open(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            Show("Could not open the browser.\n" + url);
        }
    }

    private static void Show(string text) =>
        MessageBox.Show(global::Grasshopper.Instances.DocumentEditor, text, "Galago HUB", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
