using Calago.Core.Metrics;
using Calago.Core.Observers;
using Rhino.Display;
using Rhino.Geometry;

namespace Calago.Core.Display;

public sealed class HeatmapBuilder
{
    public HeatmapBuilder(GridObserver grid, GridMetricData values, double? minValue = null, double? maxValue = null)
        : this(grid, values, minValue, maxValue, null)
    {
    }

    public HeatmapBuilder(GridObserver grid, GridMetricData values, double? minValue, double? maxValue, HeatmapStyle? style)
    {
        Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Values = values ?? throw new ArgumentNullException(nameof(values));
        if (style is not null && (minValue.HasValue || maxValue.HasValue))
            throw new ArgumentException("Use either Heatmap Style or the legacy color limits, not both.");
        Style = style ?? new HeatmapStyle(minValue, maxValue);
    }

    public GridObserver Grid { get; }
    public GridMetricData Values { get; }
    public HeatmapStyle Style { get; }
    public double? MinValue => Style.Minimum;
    public double? MaxValue => Style.Maximum;

    public HeatmapData Build()
    {
        var valueById = Values.ValueByObserverId;
        var mesh = new Mesh();
        var cellIndices = new List<int>();
        var blockedCellIndices = new List<int>();
        var missingCellIndices = new List<int>();
        var cellValues = new List<double>();
        var cellColors = new List<Color4f>();
        var visibleCells = new List<GridCell>();

        foreach (var cell in Grid.Cells)
        {
            if (cell.Blocked)
            {
                blockedCellIndices.Add(cell.CellIndex);
                continue;
            }

            var ids = cell.CornerObserverIds.Where(id => id is not null).ToList();
            if (ids.Any(id => !valueById.ContainsKey(id!) && !Values.ExcludedObserverIds.Contains(id!)))
            {
                missingCellIndices.Add(cell.CellIndex);
                continue;
            }
            // Outside-grid corners have no observer; excluded observers are expected gaps.
            if (ids.Count == 0 || ids.Any(id => Values.ExcludedObserverIds.Contains(id!)))
            {
                blockedCellIndices.Add(cell.CellIndex);
                continue;
            }
            var values = ids.Select(id => valueById[id!]).ToList();

            cellValues.Add(values.Average());
            cellIndices.Add(cell.CellIndex);
            visibleCells.Add(cell);
        }

        var domain = Style.ResolveDomain(cellValues);
        var legendValues = new List<double>();
        var legendColors = new List<System.Drawing.Color>();
        if (domain is { } limits)
        {
            for (var i = 0; i < visibleCells.Count; i++)
            {
                var color = Style.ColorAt(cellValues[i], limits.Minimum, limits.Maximum);
                var indices = visibleCells[i].CornerPoints.Select(point =>
                {
                    var index = mesh.Vertices.Add(point);
                    mesh.VertexColors.Add(color);
                    return index;
                }).ToArray();
                mesh.Faces.AddFace(indices[0], indices[1], indices[2], indices[3]);
                cellColors.Add(new Color4f(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f));
            }

            var count = limits.Minimum == limits.Maximum ? 1 : 11;
            for (var i = 0; i < count; i++)
            {
                var t = count == 1 ? 0.5 : i / (double)(count - 1);
                var value = count == 1 ? limits.Minimum : limits.Minimum * (1 - t) + limits.Maximum * t;
                legendValues.Add(value);
                legendColors.Add(Style.ColorAt(value, limits.Minimum, limits.Maximum));
            }
        }

        mesh.Normals.ComputeNormals();
        mesh.Compact();
        return new HeatmapData
        {
            Mesh = mesh,
            CellIndices = cellIndices,
            BlockedCellIndices = blockedCellIndices,
            MissingCellIndices = missingCellIndices,
            CellValues = cellValues,
            CellColors = cellColors,
            ColorMinimum = domain?.Minimum,
            ColorMaximum = domain?.Maximum,
            LegendValues = legendValues,
            LegendColors = legendColors
        };
    }

}
