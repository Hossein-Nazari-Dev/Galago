using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public sealed class PathObserver : ICellObserverSource
{
    private static int nextId;

    public PathObserver(Curve path, double spacing, double width, double eyeHeight, SampledFov sampledFov,
        bool followPath = true, string? id = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(sampledFov);
        if (!path.IsValid || !double.IsFinite(spacing) || spacing <= 0 ||
            !double.IsFinite(width) || width <= 0 || !double.IsFinite(eyeHeight))
            throw new ArgumentException("Supply a valid path, positive finite spacing and width, and a finite eye offset.");
        var length = path.GetLength();
        if (!double.IsFinite(length) || length <= 0)
            throw new ArgumentException("The path must have positive finite length.");
        var count = Math.Max(path.IsClosed ? 3 : 1, Math.Ceiling(length / spacing));
        if (count > 100_000 || (followPath && count * sampledFov.Directions.Count > 10_000_000))
            throw new ArgumentException("The path has too many samples. Increase station or ray spacing.");

        Path = path;
        Spacing = spacing;
        Width = width;
        EyeHeight = eyeHeight;
        FollowPath = followPath;
        SampledFov = sampledFov;
        GridId = string.IsNullOrWhiteSpace(id) ? $"path_{Interlocked.Increment(ref nextId):000}" : id.Trim();
        var observers = new List<PointObserver>((int)count);
        var cells = new List<GridCell>((int)count);
        var start = Edges(path.Domain.T0);
        var from = start;
        var lastDirection = Vector3d.Unset;
        var stationFov = sampledFov;
        for (var index = 0; index < count; index++)
        {
            var middle = ParameterAt((index + 0.5) / count);
            var tangent = path.TangentAt(middle);
            if (followPath && tangent != lastDirection)
            {
                stationFov = FovSampler.Sample(Orient(sampledFov.Fov, tangent), sampledFov.RaySpacing);
                lastDirection = tangent;
            }
            var to = index + 1 == count
                ? (path.IsClosed ? start : Edges(path.Domain.T1))
                : Edges(ParameterAt((index + 1) / count));
            var center = path.PointAt(middle);
            var observer = new PointObserver(center, eyeHeight, stationFov, $"{GridId}_{index:000}", GridId)
                { GridIndex = index, GridRow = 0, GridColumn = index };
            observers.Add(observer);
            cells.Add(new GridCell
            {
                CellIndex = index, Row = 0, Column = index, Center = center, ObserverId = observer.ObserverId,
                EyeOffsetZ = eyeHeight, PathDistance = (index + 0.5) * length / count,
                CornerPoints = [from.Left, from.Right, to.Right, to.Left]
            });
            from = to;
        }
        Observers = observers.AsReadOnly();
        Cells = cells.AsReadOnly();

        double ParameterAt(double fraction) => path.NormalizedLengthParameter(fraction, out var parameter)
            ? parameter : throw new ArgumentException("Could not sample the path by length.");

        (Point3d Left, Point3d Right) Edges(double parameter)
        {
            var point = path.PointAt(parameter);
            var side = Vector3d.CrossProduct(Vector3d.ZAxis, path.TangentAt(parameter));
            if (!side.Unitize()) side = Vector3d.XAxis;
            side *= width * 0.5;
            return (point + side, point - side);
        }
    }

    public Curve Path { get; }
    public double Spacing { get; }
    public double Width { get; }
    public double EyeHeight { get; }
    public bool FollowPath { get; }
    public string GridId { get; }
    public SampledFov SampledFov { get; }
    public IReadOnlyList<PointObserver> Observers { get; }
    public IReadOnlyList<GridCell> Cells { get; }

    private static IFov Orient(IFov fov, Vector3d tangent)
    {
        return fov switch
        {
            Fov1D single => new Fov1D(tangent, single.Depth),
            Fov2D horizontal when horizontal.IsOmnidirectional => horizontal,
            Fov2D horizontal => new Fov2D(horizontal.Angle, horizontal.Depth, tangent),
            ConePov cone => new ConePov(cone.HalfAngle, cone.Depth, tangent),
            SpatialPov spatial => OrientSpatial(spatial),
            _ => throw new ArgumentException("Unsupported path field of view.")
        };

        SpatialPov OrientSpatial(SpatialPov spatial)
        {
            var up = spatial.UpDirection;
            up.Transform(Transform.Rotation(spatial.Direction, tangent, Point3d.Origin));
            return new SpatialPov(spatial.Limits, spatial.Depth, tangent, up);
        }
    }
}
