using Galago.Core.Metrics;
using Galago.Core.Observers;
using Galago.Core.Results;
using System.Drawing;
using Rhino.Geometry;

namespace Galago.Core.Display;

public static class HeatmapBuilder
{
    public static IReadOnlyList<HeatmapData> Build(GridMetricData values, HeatmapStyle? style = null)
    {
        style ??= new HeatmapStyle();
        var lookup = values.ValueByObserverId;
        var grids = values.Grids.Select(grid => Collect(grid, values, lookup)).ToArray();
        var domain = style.ResolveDomain(grids.SelectMany(grid => grid.Values).ToArray());
        return grids.Select(grid => Colorize(grid, values.MetricName, style, domain)).ToArray();
    }

    internal sealed class CellData(string gridId)
    {
        internal string GridId { get; } = gridId;
        internal List<GridCell> Visible { get; } = [];
        internal List<double> Values { get; } = [];
        internal List<int> Blocked { get; } = [];
        internal List<int> Missing { get; } = [];
    }

    internal static CellData Collect(ResultGrid grid, GridMetricData data, IReadOnlyDictionary<string, double> lookup)
    {
        var cells = new CellData(grid.GridId);
        foreach (var cell in grid.Cells)
        {
            if (data.ExcludedObserverIds.Contains(cell.ObserverId))
                cells.Blocked.Add(cell.CellIndex);
            else if (!lookup.TryGetValue(cell.ObserverId, out var value))
                cells.Missing.Add(cell.CellIndex);
            else
            {
                cells.Visible.Add(cell);
                cells.Values.Add(value);
            }
        }
        return cells;
    }

    private static HeatmapData Colorize(CellData cells, string metricName, HeatmapStyle style,
        (double Minimum, double Maximum)? domain)
    {
        var mesh = new Mesh();
        var cellColors = new List<Color>();
        var legendValues = new List<double>();
        var legendColors = new List<Color>();
        if (domain is { } limits)
        {
            foreach (var value in style.GetLegendValues(limits.Minimum, limits.Maximum))
            {
                legendValues.Add(value);
                legendColors.Add(style.ColorAt(value, limits.Minimum, limits.Maximum));
            }

            for (var i = 0; i < cells.Visible.Count; i++)
            {
                var color = style.ColorAt(cells.Values[i], limits.Minimum, limits.Maximum);
                var cell = cells.Visible[i];
                var indices = Enumerable.Range(0, cell.CornerPoints.Length).Select(corner =>
                {
                    var index = mesh.Vertices.Add(cell.CornerAtEye(corner));
                    mesh.VertexColors.Add(color);
                    return index;
                }).ToArray();
                if (indices.Length == 3) mesh.Faces.AddFace(indices[0], indices[1], indices[2]);
                else mesh.Faces.AddFace(indices[0], indices[1], indices[2], indices[3]);
                cellColors.Add(color);
            }

        }

        mesh.Normals.ComputeNormals();
        mesh.Compact();
        return new HeatmapData
        {
            Mesh = mesh,
            GridId = cells.GridId,
            MetricName = metricName,
            CellIndices = cells.Visible.Select(cell => cell.CellIndex).ToList(),
            BlockedCellIndices = cells.Blocked,
            MissingCellIndices = cells.Missing,
            CellValues = cells.Values,
            CellColors = cellColors,
            ColorMinimum = domain?.Minimum,
            ColorMaximum = domain?.Maximum,
            RoundPrecision = style.RoundPrecision,
            PaletteColors = style.Colors,
            LegendValues = legendValues,
            LegendColors = legendColors
        };
    }

}
