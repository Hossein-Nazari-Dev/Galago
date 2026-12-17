using Rhino.Geometry;

namespace Galago.Core.Observers;

public sealed class GridCell
{
    public required int CellIndex { get; init; }
    public required int Row { get; init; }
    public required int Column { get; init; }
    public required Point3d Center { get; init; }
    public required Point3d[] CornerPoints { get; init; }
    public required string ObserverId { get; init; }
    public double EyeOffsetZ { get; init; }
    public double? PathDistance { get; init; }

    public Point3d CornerAtEye(int index) => CornerPoints[index] + new Vector3d(0, 0, EyeOffsetZ);
}
