using Calago.Core.Display;
using Calago.Core.Metrics;
using Calago.Core.Observers;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class HeatmapComponent()
    : CalagoComponent("Heatmap", "Heatmap", "Build a heatmap mesh from grid and metric data.", "Display")
{
    public override Guid ComponentGuid => new("6B54861B-BE96-47E0-973E-B0191855CD7E");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Grid", "G", "Grid observer object.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Metric Data", "D", "Metric data object.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Min", "Min", "Optional minimum.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Max", "Max", "Optional maximum.", GH_ParamAccess.item);
        pManager[2].Optional = true;
        pManager[3].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Heatmap", "H", "Heatmap data object.", GH_ParamAccess.item);
        pManager.AddMeshParameter("Mesh", "M", "Heatmap mesh.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Cell Values", "V", "Visible cell values.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Cell Indices", "I", "Visible cell indices.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Blocked Indices", "B", "Blocked cell indices.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? gridObject = null;
        object? dataObject = null;
        double min = 0.0;
        double max = 0.0;
        var hasMin = false;
        var hasMax = false;
        if (!da.GetData(0, ref gridObject) || gridObject is not GridObserver grid)
            return;
        if (!da.GetData(1, ref dataObject) || dataObject is not GridMetricData metricData)
            return;
        hasMin = da.GetData(2, ref min);
        hasMax = da.GetData(3, ref max);

        var heatmap = new HeatmapBuilder(grid, metricData, hasMin ? min : null, hasMax ? max : null).Build();
        da.SetData(0, heatmap);
        da.SetData(1, heatmap.Mesh);
        da.SetDataList(2, heatmap.CellValues);
        da.SetDataList(3, heatmap.CellIndices);
        da.SetDataList(4, heatmap.BlockedCellIndices);
    }
}
