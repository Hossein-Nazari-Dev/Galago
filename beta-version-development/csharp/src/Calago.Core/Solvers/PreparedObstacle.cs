using Calago.Core.Obstacles;
using Rhino.Geometry;

namespace Calago.Core.Solvers;

internal sealed class PreparedObstacle
{
    public PreparedObstacle(Obstacle source)
    {
        ObstacleId = source.ObstacleId;
        ObstacleType = source.ObstacleType;
        Brep = ToBrep(source.Geometry);
        Mesh = source.Geometry as Mesh;

        if (Brep is null && Mesh is null)
            throw new NotSupportedException($"Unsupported obstacle geometry: {source.Geometry.GetType().Name}");
    }

    public string ObstacleId { get; }
    public string ObstacleType { get; }
    public Brep? Brep { get; }
    public Mesh? Mesh { get; }

    private static Brep? ToBrep(GeometryBase geometry)
    {
        return geometry switch
        {
            Brep brep => brep,
            Extrusion extrusion => extrusion.ToBrep(),
            Surface surface => surface.ToBrep(),
            _ => null
        };
    }
}
