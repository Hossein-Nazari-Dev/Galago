using System.Drawing;
using Rhino.Geometry;

namespace Galago.Core.Display;

public sealed class HeatmapData
{
    public required string GridId { get; init; }
    public required string MetricName { get; init; }
    public double? ColorMinimum { get; init; }
    public double? ColorMaximum { get; init; }
    public int RoundPrecision { get; init; } = 4;
    public IReadOnlyList<Color> PaletteColors { get; init; } = [];
    public IReadOnlyList<double> LegendValues { get; init; } = [];
    public IReadOnlyList<System.Drawing.Color> LegendColors { get; init; } = [];
    public required Mesh Mesh { get; init; }
    public required List<int> CellIndices { get; init; }
    public required List<int> BlockedCellIndices { get; init; }
    public List<int> MissingCellIndices { get; init; } = [];
    public required List<double> CellValues { get; init; }
    public required List<Color> CellColors { get; init; }
}
