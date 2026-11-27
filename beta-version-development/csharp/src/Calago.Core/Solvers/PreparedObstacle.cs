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

    public bool ContainsOrTouches(Point3d point, double tolerance)
    {
        if (Brep is not null)
        {
            if (Brep.IsSolid && Brep.IsPointInside(point, tolerance, false))
                return true;
            var closest = Brep.ClosestPoint(point);
            return closest.IsValid && closest.DistanceTo(point) <= tolerance;
        }

        if (Mesh is not null)
        {
            if (Mesh.IsClosed && Mesh.IsPointInside(point, tolerance, false))
                return true;
            var closest = Mesh.ClosestMeshPoint(point, tolerance);
            return closest is not null && closest.Point.DistanceTo(point) <= tolerance;
        }

        return false;
    }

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
