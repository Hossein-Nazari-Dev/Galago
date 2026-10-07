using Rhino.Geometry;

namespace Calago.Core.Obstacles;

public sealed class TreeObstacle(GeometryBase geometry, string? obstacleId = null)
    : Obstacle(geometry, obstacleId, "tree");
