using Calago.Core.Fov;
using Calago.Core.Observers;
using Rhino.Geometry;

namespace Calago.Core.Results;

public sealed class IsovistResult
{
    public IsovistResult(IObserver observer, IFov? fov, Curve? boundary, IEnumerable<RayResult>? rays, string status = "valid", IEnumerable<string>? warnings = null)
    {
        ObserverId = observer.ObserverId;
        ObserverSetId = observer.ObserverSetId;
        Position = observer.Position;
        Eye = observer.Eye;
        FovKind = fov?.Kind;
        FovDepth = fov?.Depth;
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
    public Curve? Boundary { get; }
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
