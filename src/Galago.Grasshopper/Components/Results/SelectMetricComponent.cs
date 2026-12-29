using System.Drawing;
using System.Windows.Forms;
using Galago.Core.Results;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class SelectMetricComponent : GH_ValueList
{
    private const string Automatic = "automatic";

    public SelectMetricComponent()
    {
        Name = "Select Metric";
        NickName = "Metric";
        Description = "Connect directly to Metric on Result Metrics. The list follows the connected Results.";
        Category = "Galago";
        SubCategory = "4 Results";
        ListMode = GH_ValueListMode.DropDown;
        ListItems.Clear();
        ListItems.Add(new GH_ValueListItem("Automatic", Expression(Automatic)) { Selected = true });
    }

    public override GH_Exposure Exposure => GH_Exposure.primary;
    public override Guid ComponentGuid => new("AED9BD20-CEF5-4245-A046-D945E334EF7A");
    protected override Bitmap? Icon => IconLoader.Load("grid_metrics.png");

    public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
    {
        base.AppendAdditionalMenuItems(menu);
        ComponentWiki.AppendOnlineHelp(menu, GetType());
    }

    public override void AddedToDocument(GH_Document document)
    {
        base.AddedToDocument(document);
        document.SolutionEnd += UpdateAfterSolution;
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        document.SolutionEnd -= UpdateAfterSolution;
        base.RemovedFromDocument(document);
    }

    private void UpdateAfterSolution(object sender, GH_SolutionEventArgs args)
    {
        if (OnPingDocument() is not { } document || Matches(AvailableKeys())) return;
        // Change the list between solutions. Its selected value may feed the component we read.
        document.ScheduleSolution(1, scheduled =>
        {
            if (OnPingDocument() == scheduled && SyncItems(AvailableKeys()))
                ExpireSolution(false);
        });
    }

    private string[] AvailableKeys()
    {
        string[]? common = null;
        foreach (var recipient in Recipients)
        {
            if (recipient.Attributes.Parent?.DocObject is not IsovistMetricsComponent metrics ||
                !ReferenceEquals(recipient, metrics.Params.Input[1])) continue;

            var directions = metrics.Params.Input[2].VolatileData.AllData(true).ToArray();
            var hasReference = directions.Length > 0 &&
                directions.All(value => GrasshopperValue.Unwrap(value) is Vector3d vector &&
                    IsovistMetricsComponent.IsValidReference(vector));
            foreach (var item in metrics.Params.Input[0].VolatileData.AllData(true))
            {
                if (GrasshopperValue.Unwrap(item) is not IsovistResultSet results) continue;
                var keys = IsovistMetricsComponent.ChoicesFor(results).Where(key => key != "drift_angle" || hasReference);
                common = common is null ? keys.ToArray() : common.Intersect(keys, StringComparer.Ordinal).ToArray();
            }
        }
        return [Automatic, .. (common ?? [])];
    }

    private bool SyncItems(string[] keys)
    {
        if (Matches(keys)) return false;
        var oldSelection = SelectedItems.FirstOrDefault()?.Expression;
        var nextSelection = keys.Select(Expression).Contains(oldSelection) ? oldSelection : Expression(Automatic);
        ListItems.Clear();
        foreach (var key in keys)
        {
            var expression = Expression(key);
            ListItems.Add(new GH_ValueListItem(IsovistMetricsComponent.Label(key), expression)
                { Selected = expression == nextSelection });
        }
        Attributes?.ExpireLayout();
        return oldSelection != nextSelection;
    }

    private bool Matches(string[] keys) => ListItems.Select(item => item.Expression).SequenceEqual(keys.Select(Expression));

    private static string Expression(string key) => $"\"{key}\"";
}
