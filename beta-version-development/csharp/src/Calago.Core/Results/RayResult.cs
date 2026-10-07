using Rhino.Geometry;

namespace Calago.Core.Results;

public sealed class RayResult
{
    public required Line Ray { get; init; }
    public required Point3d EndPoint { get; init; }
    public required double Distance { get; init; }
    public bool Hit { get; init; }
    public Point3d? HitPoint { get; init; }
    public string? ObstacleId { get; init; }
    public string? ObstacleType { get; init; }
}
