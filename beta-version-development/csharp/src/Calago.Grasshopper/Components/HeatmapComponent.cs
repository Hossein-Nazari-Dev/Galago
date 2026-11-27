using Calago.Core.Display;
using Calago.Core.Metrics;
using Calago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class HeatmapComponent()
    : CalagoComponent("Heatmap", "Heatmap", "Color a grid mesh from per-observer metric data.", "Results")
{
    public override Guid ComponentGuid => new("6B54861B-BE96-47E0-973E-B0191855CD7E");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Grid", "G", "Observer Grid object that supplies mesh topology and blocked-cell flags.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Metric Data", "D", "Grid metric data object from Select Metric.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Color Minimum", "Min", "Legacy lower color limit. Leave empty when using Style; otherwise defaults to visible-cell minimum.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Color Maximum", "Max", "Legacy upper color limit. Leave empty when using Style; otherwise defaults to visible-cell maximum.", GH_ParamAccess.item);
        pManager[2].Optional = true;
        pManager[3].Optional = true;
        pManager.AddGenericParameter("Style", "Style", "Optional Heatmap Style object controlling both color range and palette. When connected, leave Color Minimum and Color Maximum empty.", GH_ParamAccess.item);
        pManager[4].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Heatmap", "H", "Heatmap data object containing mesh, cell values, colors, and hidden blocked cells.", GH_ParamAccess.item);
        pManager.AddMeshParameter("Mesh", "M", "Colored heatmap mesh. Blocked cells and cells with unavailable metrics are omitted.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Cell Values", "V", "Metric value assigned to each visible mesh cell.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Cell Indices", "I", "Grid cell indices that are visible in the heatmap mesh.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Excluded Cell Indices", "Excluded", "Cells omitted due to obstacles, excluded observers, or no in-grid observers.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Missing Data Cell Indices", "Missing", "Cells omitted because assigned observer values are unexpectedly absent or unavailable. Separate from expected exclusions.", GH_ParamAccess.list);
        pManager.AddIntervalParameter("Used Color Range", "Range", "Actual numeric color limits. Empty if no visible data and no complete fixed range. Constant data retains an equal-ended range.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Legend Values", "Labels", "Eleven ascending sample values across the color range, or one for a constant range. Pair with Legend Colors.", GH_ParamAccess.list);
        pManager.AddColourParameter("Legend Colors", "Colors", "Colors matching Legend Values, using exactly the same mapping as the mesh. These are legend data, not viewport text.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? gridObject = null;
        object? dataObject = null;
        double min = 0.0;
        double max = 0.0;
        var hasMin = false;
        var hasMax = false;
        if (!da.GetData(0, ref gridObject) || GrasshopperValue.Unwrap(gridObject) is not GridObserver grid)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Grid input must come from the Galago Observer Grid component.");
            return;
        }
        if (!da.GetData(1, ref dataObject) || GrasshopperValue.Unwrap(dataObject) is not GridMetricData metricData)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Metric Data input must come from the Galago Select Metric component.");
            return;
        }
        hasMin = da.GetData(2, ref min);
        hasMax = da.GetData(3, ref max);

        object? styleObject = null;
        HeatmapStyle? style = null;
        if (da.GetData(4, ref styleObject))
        {
            style = GrasshopperValue.Unwrap(styleObject) as HeatmapStyle;
            if (style is null)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Style input must come from Heatmap Style.");
                return;
            }
        }
        HeatmapData heatmap;
        try
        {
            heatmap = new HeatmapBuilder(grid, metricData, hasMin ? min : null, hasMax ? max : null, style).Build();
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
            return;
        }
        if (heatmap.MissingCellIndices.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                $"Omitted {heatmap.MissingCellIndices.Count} cells with missing metric values. Cell indices: {string.Join(", ", heatmap.MissingCellIndices)}");
        if (heatmap.CellIndices.Count == 0 && heatmap.MissingCellIndices.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No cells have usable metric data; the heatmap mesh is empty.");
        da.SetData(0, heatmap);
        da.SetData(1, heatmap.Mesh);
        da.SetDataList(2, heatmap.CellValues);
        da.SetDataList(3, heatmap.CellIndices);
        da.SetDataList(4, heatmap.BlockedCellIndices);
        da.SetDataList(5, heatmap.MissingCellIndices);
        if (heatmap.ColorMinimum is { } low && heatmap.ColorMaximum is { } high)
            da.SetData(6, new Interval(low, high));
        da.SetDataList(7, heatmap.LegendValues);
        da.SetDataList(8, heatmap.LegendColors);
    }
}
