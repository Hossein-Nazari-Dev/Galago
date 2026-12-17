using Rhino.Geometry;

namespace Galago.Core.Results;

public sealed class RayResult
{
    public required Line Ray { get; init; }
    public required Point3d EndPoint { get; init; }
    public required double Distance { get; init; }
    public bool IsRefinement { get; internal set; }
    public bool Hit { get; init; }
    public Point3d? HitPoint { get; init; }
    public string? ObstacleId { get; init; }
    public string? ObstacleType { get; init; }
    public IReadOnlyList<RayPassage> Passages { get; init; } = [];
    internal bool TouchesPorousObstacle { get; init; }
}

public sealed record RayPassage(string ObstacleId, string ObstacleType, int PartIndex,
    Point3d Point, double Distance, double Transmission);
