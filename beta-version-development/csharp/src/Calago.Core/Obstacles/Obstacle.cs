using Rhino.Geometry;

namespace Calago.Core.Obstacles;

public class Obstacle
{
    private static int _counter;

    public Obstacle(GeometryBase geometry, string? obstacleId = null, string obstacleType = "obstacle")
    {
        Geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
        if (!Geometry.IsValid)
            throw new ArgumentException("Obstacle geometry is invalid.", nameof(geometry));

        ObstacleId = string.IsNullOrWhiteSpace(obstacleId) ? $"obs_{_counter++:000}" : obstacleId;
        ObstacleType = string.IsNullOrWhiteSpace(obstacleType) ? "obstacle" : obstacleType;
    }

    public string ObstacleId { get; }
    public string ObstacleType { get; }
    public GeometryBase Geometry { get; }

    public override string ToString() => $"Obstacle(id={ObstacleId}, type={ObstacleType}, geometry={Geometry.GetType().Name})";
}
