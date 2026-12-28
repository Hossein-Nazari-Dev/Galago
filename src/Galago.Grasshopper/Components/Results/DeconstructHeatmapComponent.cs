using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class DeconstructHeatmapComponent()
    : GalagoComponent("Deconstruct Heatmap", "DeMap", "Read grid cells and the color scale stored in a Heatmap.", "4 Results", "deconstruct_heatmap.png")
{
    public override Guid ComponentGuid => new("5e84f7c4-dd85-4610-8d59-0699731762f1");

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddParameter(new HeatmapParameter(), "Heatmap", "Heatmap", "Connect Heatmap from Galago.", GH_ParamAccess.item);

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Grid ID", "Grid ID", "Source grid identifier.", GH_ParamAccess.item);
        pManager.AddColourParameter("Cell Colors", "Cell Colors", "Colors in the same order as Cell Values.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Cell Values", "Cell Values", "Metric value assigned to each visible mesh cell.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Cell Indices", "Indices", "Grid cell indices that are visible in the heatmap mesh.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Excluded Cell Indices", "Excluded", "Cells omitted due to obstacles, excluded observers, or no in-grid observers.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Missing Data Cell Indices", "Missing", "Cells omitted because assigned observer values are unexpectedly absent or unavailable. Separate from expected exclusions.", GH_ParamAccess.list);
        pManager.AddIntervalParameter("Used Color Range", "Used Range", "Actual numeric color limits. Empty if no visible data and no complete fixed range. Constant data retains an equal-ended range.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Legend Values", "Legend Vals", "Ascending values across the color range, or one for a constant range. Pair with Legend Colors.", GH_ParamAccess.list);
        pManager.AddColourParameter("Legend Colors", "Legend Colors", "Colors matching Legend Values, using exactly the same mapping as the mesh. These are legend data, not viewport text.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        HeatmapGoo? input = null;
        if (!da.GetData(0, ref input) || input?.Value is not { } heatmap) return;
        da.SetData(0, heatmap.GridId);
        da.SetDataList(1, heatmap.CellColors);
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

