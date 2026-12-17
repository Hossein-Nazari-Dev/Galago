using Rhino.Geometry;

namespace Galago.Core.Obstacles;

public sealed class BuildingObstacle(GeometryBase geometry, string? obstacleId = null)
    : Obstacle(geometry, obstacleId, "building");
