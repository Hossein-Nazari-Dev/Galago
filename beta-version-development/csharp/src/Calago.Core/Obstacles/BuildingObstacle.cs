using Rhino.Geometry;

namespace Calago.Core.Obstacles;

public sealed class BuildingObstacle(GeometryBase geometry, string? obstacleId = null)
    : Obstacle(geometry, obstacleId, "building");
