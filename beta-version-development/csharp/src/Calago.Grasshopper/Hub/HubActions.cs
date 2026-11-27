using System.Diagnostics;
using System.Windows.Forms;

namespace Calago.Grasshopper.Hub;

internal static class HubActions
{
    internal static void JoinCommunity()
    {
        var url = HubLinks.Load().CommunityUrl;
        if (!HubLinks.IsHttps(url))
        {
            Show("The community page is not configured yet.");
            return;
        }

        Open(url);
    }

    internal static void Learn()
    {
        var url = HubLinks.Load().LearnUrl;
        if (!HubLinks.IsHttps(url))
        {
            Show("The learning page is not configured yet.");
            return;
        }

        Open(url);
    }

    internal static void CheckUpdate()
    {
        var url = HubLinks.Load().RepositoryUrl;
        if (!HubLinks.IsHttps(url))
        {
            Show("The update page is not configured yet.");
            return;
        }

        Open(url);
    }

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
