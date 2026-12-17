using Rhino.Geometry;

namespace Galago.Core.Obstacles;

internal sealed class PreparedObstacle : IDisposable
{
    public PreparedObstacle(Obstacle source, int partIndex)
    {
        ObstacleId = source.ObstacleId;
        ObstacleType = source.ObstacleType;
        PartIndex = partIndex;
        var part = source.Parts[partIndex];
        Transmission = part.Transmission;
        if (IsPorous)
            foreach (var character in ObstacleId)
                seed = Mix(seed ^ character);
        Brep = ToBrep(part.Geometry);
        ownsBrep = Brep is not null && !ReferenceEquals(Brep, part.Geometry);
        Mesh = part.Geometry as Mesh;

        if (Brep is null && Mesh is null)
            throw new ArgumentException($"Unsupported obstacle geometry: {part.Geometry.GetType().Name}");
    }

    private readonly bool ownsBrep;
    private readonly ulong seed;

    public void Dispose()
    {
        if (ownsBrep) Brep?.Dispose();
    }

    public string ObstacleId { get; }
    public string ObstacleType { get; }
    public int PartIndex { get; }
    public double Transmission { get; }
    public bool IsPorous => Transmission is > 0 and < 1;
    public Brep? Brep { get; }
    public Mesh? Mesh { get; }

    internal bool AllowsPassage(Point3d origin, Vector3d direction)
    {
        if (!IsPorous) return Transmission == 1;
        return PassageSample(seed, origin, direction) < Transmission;
    }

    internal static double PassageSample(ulong seed, Point3d origin, Vector3d direction)
    {
        static double Quantize(double value)
        {
            var rounded = Math.Round(value, 8);
            return rounded == 0 ? 0 : rounded;
        }

        var x = Quantize(direction.X);
        var y = Quantize(direction.Y);
        var z = Quantize(direction.Z);
        if (x < 0 || (x == 0 && (y < 0 || (y == 0 && z < 0))))
            direction = -direction;
        // The moment identifies the same sight line from either end.
        var moment = Vector3d.CrossProduct(new Vector3d(origin.X, origin.Y, origin.Z), direction);
        var hash = seed;
        hash = Add(hash, direction.X);
        hash = Add(hash, direction.Y);
        hash = Add(hash, direction.Z);
        hash = Add(hash, moment.X);
        hash = Add(hash, moment.Y);
        hash = Add(hash, moment.Z);
        return (hash >> 11) * (1.0 / (1UL << 53));

        static ulong Add(ulong hash, double value) => Mix(hash ^ (ulong)BitConverter.DoubleToInt64Bits(Quantize(value)));
    }

    private static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }

    internal double DistanceToObstacle(Point3d point, double tolerance, double searchRadius)
    {
        if (Brep is not null)
        {
            if (Brep.IsSolid && Brep.IsPointInside(point, tolerance, false))
                return 0;
            var closest = Brep.ClosestPoint(point);
            return closest.IsValid ? closest.DistanceTo(point) : double.PositiveInfinity;
        }

        if (Mesh is not null)
        {
            if (Mesh.IsClosed && Mesh.IsPointInside(point, tolerance, false))
                return 0;
            var closest = Mesh.ClosestMeshPoint(point, searchRadius);
            return closest?.Point.DistanceTo(point) ?? double.PositiveInfinity;
        }

        return double.PositiveInfinity;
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
