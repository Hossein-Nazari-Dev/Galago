using Galago.Core.Observers;
using Galago.Core.Obstacles;

namespace Galago.Core.Environment;

public sealed class GalagoEnvironment
{

    public GalagoEnvironment(IEnumerable<object>? observers = null, IEnumerable<Obstacle>? obstacles = null, string? sceneName = null, SceneOptions? options = null)
    {
        Options = options ?? SceneOptions.Default;
        SceneName = string.IsNullOrWhiteSpace(sceneName) ? "Unknown" : sceneName.Trim();

        var sources = (observers ?? []).ToList();
        var candidates = new List<IObserver>();
        var gridPoints = new HashSet<IObserver>();
        foreach (var source in sources)
        {
            switch (source)
            {
                case ICellObserverSource grid:
                    candidates.AddRange(grid.Observers);
                    gridPoints.UnionWith(grid.Observers);
                    break;
                case IObserver observer:
                    candidates.Add(observer);
                    break;
                default:
                    throw new ArgumentException("Observers must be point or grid observers.", nameof(observers));
            }
        }

        ObserverSources = sources.AsReadOnly();
        Obstacles = (obstacles ?? []).ToList().AsReadOnly();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var observer in candidates)
            if (!ids.Add(observer.ObserverId))
                throw new ArgumentException($"Duplicate Observer ID '{observer.ObserverId}'. Use unique observer and grid IDs within a scene.");

        ids.Clear();
        foreach (var grid in ObserverSources.OfType<ICellObserverSource>())
            if (!ids.Add(grid.GridId))
                throw new ArgumentException($"Duplicate Grid ID '{grid.GridId}'. Use unique grid IDs within a scene.");

        var excluded = new Dictionary<string, ExclusionReason>(StringComparer.Ordinal);
        var warnings = new List<string>();
        var radius = Math.Max(ContactTolerance, Options.ObstacleClearance);
        foreach (var source in Obstacles)
        for (var index = 0; index < source.Parts.Count; index++)
        {
            using var obstacle = new PreparedObstacle(source, index);
            ValidateEyes(candidates, gridPoints, excluded, source.ObstacleId, Options.ObstacleClearance,
                eye => obstacle.DistanceToObstacle(eye, ContactTolerance, radius), warnings);
        }

        if (Options.BoundaryClearance > 0)
        {
            foreach (var grid in ObserverSources.OfType<GridObserver>())
            {
                // Translating the eye back by the grid offset is equivalent to moving
                // the entire boundary to eye level, even on a sloped grid.
                var offset = new Rhino.Geometry.Vector3d(0, 0, grid.EyeHeight);
                ValidateBoundary(grid.Observers, excluded, Options.BoundaryClearance, eye =>
                {
                    var point = eye - offset;
                    if (!grid.Boundary.ClosestPoint(point, out var t))
                        throw new ArgumentException($"Cannot evaluate the boundary of grid {grid.GridId}.");
                    return point.DistanceTo(grid.Boundary.PointAt(t));
                });
            }
        }

        ClearanceWarnings = warnings.AsReadOnly();
        Exclusions = excluded;
        ExcludedObserverIds = excluded.Keys.ToHashSet(StringComparer.Ordinal);
        Observers = candidates.Where(o => !excluded.ContainsKey(o.ObserverId)).ToList().AsReadOnly();
    }

    internal static void ValidateEyes(IEnumerable<IObserver> candidates, IReadOnlySet<IObserver> gridPoints,
        Dictionary<string, ExclusionReason> excluded, string obstacleId, double clearance,
        Func<Rhino.Geometry.Point3d, double> distanceToObstacle, List<string> warnings)
    {
        foreach (var observer in candidates)
        {
            if (excluded.TryGetValue(observer.ObserverId, out var reason) && reason == ExclusionReason.ObstacleContact)
                continue;
            var distance = distanceToObstacle(observer.Eye);
            if (distance <= ContactTolerance)
            {
                if (!gridPoints.Contains(observer))
                    throw new ArgumentException($"Point Observer '{observer.ObserverId}' has its eye inside or on obstacle '{obstacleId}'. Move the point or change Eye Offset Z.");
                excluded[observer.ObserverId] = ExclusionReason.ObstacleContact;
            }
            else if (distance < clearance)
            {
                if (gridPoints.Contains(observer))
                    excluded[observer.ObserverId] = ExclusionReason.ObstacleClearance;
                else
                    warnings.Add(FormattableString.Invariant(
                        $"Point Observer '{observer.ObserverId}' retained. Eye distance to obstacle '{obstacleId}' is {distance:G12} model units, below Obstacle Clearance {clearance:G12}. Check the point or Eye Offset Z."));
            }
        }
    }

    internal static void ValidateBoundary(IEnumerable<IObserver> grid, Dictionary<string, ExclusionReason> excluded,
        double clearance, Func<Rhino.Geometry.Point3d, double> distanceToBoundary)
    {
        foreach (var observer in grid)
            if (!excluded.ContainsKey(observer.ObserverId) && distanceToBoundary(observer.Eye) < clearance)
                excluded.Add(observer.ObserverId, ExclusionReason.BoundaryClearance);
    }

    public IReadOnlyList<string> ClearanceWarnings { get; }
    public SceneOptions Options { get; }
    public IReadOnlyDictionary<string, ExclusionReason> Exclusions { get; }

    public const double ContactTolerance = 0.001;
    public string SceneName { get; }
    public string? ScenePath { get; internal set; }
    public string? Units { get; internal set; }
    public IReadOnlyList<object> ObserverSources { get; }
    public IReadOnlyList<IObserver> Observers { get; }
    public IReadOnlyList<Obstacle> Obstacles { get; }
    public IReadOnlySet<string> ExcludedObserverIds { get; }

    public override string ToString() => $"Scene(name={SceneName}, observers={Observers.Count}, excluded={ExcludedObserverIds.Count}, obstacles={Obstacles.Count})";
}
