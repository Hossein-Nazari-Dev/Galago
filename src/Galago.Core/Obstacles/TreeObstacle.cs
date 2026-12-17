using Rhino.Geometry;

namespace Galago.Core.Obstacles;

public sealed class TreeObstacle : Obstacle
{
    public TreeObstacle(GeometryBase geometry, string? obstacleId = null) : this(geometry, obstacleId, 0) { }

    public TreeObstacle(GeometryBase geometry, string? obstacleId, double porosityPercent)
        : base([new ObstaclePart(geometry, ValidatePorosity(porosityPercent) / 100)], obstacleId, "tree") { }

    private static double ValidatePorosity(double percent) =>
        double.IsFinite(percent) && (percent == 0 || percent is >= 5 and <= 95) ? percent
            : throw new ArgumentException("Porosity must be 0 (opaque) or a percentage from 5 to 95.");
}
