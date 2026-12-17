using Rhino.Geometry;

namespace Galago.Core.Obstacles;

public sealed class BuildingAssembly(IEnumerable<GeometryBase> opaque, IEnumerable<GeometryBase> transparent,
    string? obstacleId = null)
    : Obstacle(opaque.Select(geometry => new ObstaclePart(geometry, 0))
        .Concat(transparent.Select(geometry => new ObstaclePart(geometry, 1))), obstacleId, "building");
