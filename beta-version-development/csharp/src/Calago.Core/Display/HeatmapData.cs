using Rhino.Display;
using Rhino.Geometry;

namespace Calago.Core.Display;

public sealed class HeatmapData
{
    public double? ColorMinimum { get; init; }
    public double? ColorMaximum { get; init; }
    public IReadOnlyList<double> LegendValues { get; init; } = [];
    public IReadOnlyList<System.Drawing.Color> LegendColors { get; init; } = [];
    public required Mesh Mesh { get; init; }
    public required List<int> CellIndices { get; init; }
    public required List<int> BlockedCellIndices { get; init; }
    public List<int> MissingCellIndices { get; init; } = [];
    public required List<double> CellValues { get; init; }
    public required List<Color4f> CellColors { get; init; }
}
