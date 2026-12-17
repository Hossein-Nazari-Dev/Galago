using System.Drawing;
using Galago.Core.Results;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;

namespace Galago.Grasshopper.Components;

public sealed class SelectMetricComponent : GH_ValueList
{
    public SelectMetricComponent()
    {
        Name = "Select Metric";
        NickName = "Metric";
        Description = "Connect to Metric on Result Metrics. Automatic follows the solver family.";
        Category = "Galago";
        SubCategory = "4 Results";
        ListMode = GH_ValueListMode.DropDown;
        ListItems.Clear();
        ListItems.Add(new GH_ValueListItem("Automatic", "\"automatic\"") { Selected = true });
        foreach (var key in IsovistMetricsComponent.Choices(null).Concat(VisibilityGraphData.MetricNames))
            ListItems.Add(new GH_ValueListItem(IsovistMetricsComponent.Label(key), $"\"{key}\"") { Selected = false });
    }

    public override GH_Exposure Exposure => GH_Exposure.primary;
    public override Guid ComponentGuid => new("AED9BD20-CEF5-4245-A046-D945E334EF7A");
    protected override Bitmap? Icon => IconLoader.Load("grid_metrics.png");
}
