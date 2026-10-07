using Rhino.Geometry;

namespace Calago.Core.Observers;

public sealed class GridCell
{
    public required int CellIndex { get; init; }
    public required int Row { get; init; }
    public required int Column { get; init; }
    public required Point3d Center { get; init; }
    public required Point3d[] CornerPoints { get; init; }
    public required string?[] CornerObserverIds { get; init; }
    public bool Blocked { get; set; }
    public string? BlockedObstacleId { get; set; }
    public string? BlockedObstacleType { get; set; }
}
