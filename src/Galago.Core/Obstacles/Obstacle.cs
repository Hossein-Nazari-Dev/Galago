using Rhino.Geometry;

namespace Galago.Core.Obstacles;

public class Obstacle
{
    private static int _counter;

    internal static bool SupportsGeometry(GeometryBase geometry) =>
        geometry is Brep or Mesh or Surface or Extrusion;

    public Obstacle(GeometryBase geometry, string? obstacleId = null, string obstacleType = "obstacle")
        : this([new ObstaclePart(geometry, 0)], obstacleId, obstacleType)
    {
    }

    private protected Obstacle(IEnumerable<ObstaclePart> parts, string? obstacleId, string obstacleType)
    {
        var items = parts.ToList();
        if (items.Count == 0) throw new ArgumentException("Supply at least one obstacle geometry.");
        foreach (var part in items)
        {
            ArgumentNullException.ThrowIfNull(part.Geometry);
            if (!SupportsGeometry(part.Geometry))
                throw new ArgumentException($"Unsupported obstacle geometry ({part.Geometry.GetType().Name}). Supply a Brep, Mesh, Surface, or Extrusion.");
            if (!part.Geometry.IsValid)
                throw new ArgumentException($"The obstacle {part.Geometry.GetType().Name} is invalid. Repair or replace the geometry.");
            if (!double.IsFinite(part.Transmission) || part.Transmission is < 0 or > 1)
                throw new ArgumentException("Optical transmission must be between zero and one.");
        }

        Parts = items.AsReadOnly();
        ObstacleId = string.IsNullOrWhiteSpace(obstacleId) ? $"obs_{_counter++:000}" : obstacleId;
        ObstacleType = string.IsNullOrWhiteSpace(obstacleType) ? "obstacle" : obstacleType;
    }

    public string ObstacleId { get; }
    public string ObstacleType { get; }
    public GeometryBase Geometry => Parts[0].Geometry;
    public IReadOnlyList<ObstaclePart> Parts { get; }

    public override string ToString() => $"Obstacle(id={ObstacleId}, type={ObstacleType}, geometry={Geometry.GetType().Name})";
}

public sealed record ObstaclePart(GeometryBase Geometry, double Transmission);
