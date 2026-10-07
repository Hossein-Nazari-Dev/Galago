using Rhino.Display;
using Rhino.Geometry;

namespace Calago.Core.Display;

public sealed class HeatmapData
{
    public required Mesh Mesh { get; init; }
    public required List<int> CellIndices { get; init; }
    public required List<int> BlockedCellIndices { get; init; }
    public required List<double> CellValues { get; init; }
    public required List<Color4f> CellColors { get; init; }
}
