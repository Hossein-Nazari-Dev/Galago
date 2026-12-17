using Galago.Core.Fov;
using Galago.Core.Observers;
using Rhino.Geometry;

namespace Galago.Core.Results;

public sealed class IsovistResult
{
    public IsovistResult(IObserver observer, IFov? fov, Curve? boundary, IEnumerable<RayResult>? rays, string status = "valid", IEnumerable<string>? warnings = null)
        : this(observer.ObserverId, observer.ObserverSetId, observer.Position, observer.Eye, fov?.Kind, fov?.Depth,
            observer.SampledFov?.RaySpacing, fov is Fov2D { IsOmnidirectional: true }, boundary, rays, status, warnings)
    {
        SpatialLayout = observer.SampledFov?.SpatialLayout;
    }

    internal IsovistResult(string observerId, string? observerSetId, Point3d position, Point3d eye,
        FovKind? kind, double? depth, double? spacing, bool fullTurn, Curve? boundary,
        IEnumerable<RayResult>? rays, string status, IEnumerable<string>? warnings)
    {
        ObserverId = observerId;
        ObserverSetId = observerSetId;
        Position = position;
        Eye = eye;
        FovKind = kind;
        FovDepth = depth;
        RaySpacing = spacing;
        FullTurn = fullTurn;
        Boundary = boundary;
        Rays = (rays ?? []).ToList();
        Status = status;
        Warnings = (warnings ?? []).ToList();
    }

    public string ObserverId { get; }
    public string? ObserverSetId { get; }
    public Point3d Position { get; }
    public Point3d Eye { get; }
    public FovKind? FovKind { get; }
    public double? FovDepth { get; }
    public double? RaySpacing { get; }
    public Curve? Boundary { get; }
    internal SpatialSampleLayout? SpatialLayout { get; }
    internal bool FullTurn { get; }
    public Mesh? BoundaryMesh { get; init; }
    public double? Volume { get; init; }
    public int RefinementRayCount { get; init; }
    public List<RayResult> Rays { get; }
    public string Status { get; }
    public List<string> Warnings { get; }
    public int RayCount => Rays.Count;
    public int HitCount => Rays.Count(ray => ray.Hit);
    public int MissCount => RayCount - HitCount;
    public IReadOnlyList<double> Distances => Rays.Select(ray => ray.Distance).ToList();
    public IReadOnlyDictionary<string, int> HitCountsByObstacleType => Rays
        .Where(ray => ray.Hit)
        .GroupBy(ray => ray.ObstacleType ?? "unknown")
        .ToDictionary(group => group.Key, group => group.Count());

    public override string ToString() => $"IsovistResult(observer={ObserverId}, rays={RayCount}, status={Status})";
}
