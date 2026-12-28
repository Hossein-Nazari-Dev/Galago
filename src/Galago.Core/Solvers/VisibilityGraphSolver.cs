using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Obstacles;
using Galago.Core.Results;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Galago.Core.Solvers;

public static class VisibilityGraphSolver
{
    public static IsovistResultSet Solve(GalagoEnvironment scene, bool directed, double? viewDepth, double tolerance) =>
        Solve(scene, directed, viewDepth, tolerance, null);

    internal static IsovistResultSet Solve(GalagoEnvironment scene, bool directed, double? viewDepth, double tolerance,
        Action<SolveProgress>? progress)
    {
        IsovistResultSet? result = null;
        foreach (var update in SolveSteps(scene, directed, viewDepth, tolerance, value => result = value, interactive: false))
            progress?.Invoke(update);
        return result!;
    }

    internal static IEnumerable<SolveProgress> SolveSteps(GalagoEnvironment scene, bool directed, double? viewDepth,
        double tolerance, Action<IsovistResultSet> complete, bool interactive = true)
    {
        if (viewDepth is double depth && (!double.IsFinite(depth) || depth <= 0))
            throw new ArgumentException("View Depth must be finite and greater than zero.");
        if (!double.IsFinite(tolerance) || tolerance <= 0)
            throw new ArgumentException("Intersection Tolerance must be finite and greater than zero.");

        var observers = scene.Observers;
        if (directed && observers.Any(observer => observer.Fov is null))
            throw new ArgumentException("Directed visibility requires Sample FOV on every observer.");

        var preparing = Progress(SolveStage.Preparing, observers.Count, 0, PairCount(observers.Count));
        yield return preparing;
        var obstacles = new List<PreparedObstacle>();
        try
        {
            foreach (var obstacle in scene.Obstacles)
            for (var index = 0; index < obstacle.Parts.Count; index++)
            {
                obstacles.Add(new PreparedObstacle(obstacle, index));
                if (interactive) yield return preparing;
            }
            VisibilityGraphData? graph = null;
            foreach (var update in BuildSteps(observers.Select(o => o.Eye).ToArray(), observers.Select(o => o.Fov).ToArray(),
                         directed, viewDepth, tolerance, (a, b) => IsBlocked(a, b, obstacles, tolerance), value => graph = value, interactive))
                yield return update;
            var rows = observers.Select(o => new IsovistResult(o, o.Fov, null, null, "valid_graph"));
            var grids = scene.ObserverSources.OfType<Observers.ICellObserverSource>().ToArray();
            complete(new IsovistResultSet(rows, observers.Count == 0 ? "empty" : "valid", null, scene.ExcludedObserverIds)
            {
                Graph = graph,
                Grids = grids.Select(g => new ResultGrid(g.GridId, g.Cells.ToArray(), g.SampledFov?.Fov.Kind)).ToArray(),
                ExcludedEyes = grids.SelectMany(g => g.Observers).Where(o => scene.ExcludedObserverIds.Contains(o.ObserverId))
                    .ToDictionary(o => o.ObserverId, o => o.Eye, StringComparer.Ordinal)
            });
        }
        finally
        {
            foreach (var obstacle in obstacles) obstacle.Dispose();
        }
    }

    internal static IEnumerable<SolveProgress> BuildSteps(Point3d[] eyes, IFov?[] views, bool directed, double? viewDepth,
        double tolerance, Func<Point3d, Point3d, bool> blocked, Action<VisibilityGraphData> complete, bool interactive)
    {
        var pairs = PairCount(eyes.Length);
        if (pairs > Array.MaxLength / 2)
            throw new ArgumentException("The graph can exceed adjacency storage capacity. Use a smaller grid.");
        var neighbors = eyes.Select(_ => new List<int>()).ToArray();
        long checkedPairs = 0;
        long nextReport = 1;
        var reportStep = interactive ? 1 : Math.Clamp(pairs / 100, 1, 32);
        yield return Progress(SolveStage.CheckingPairs, eyes.Length, checkedPairs, pairs);
        for (var i = 0; i < eyes.Length; i++)
        for (var j = i + 1; j < eyes.Length; j++, checkedPairs++)
        {
            // Count every completed candidate, including short-circuits for depth and direction.
            if (checkedPairs == nextReport)
            {
                yield return Progress(SolveStage.CheckingPairs, eyes.Length, checkedPairs, pairs);
                nextReport += reportStep;
            }
            var direction = eyes[j] - eyes[i];
            var distance = direction.Length;
            if (distance == 0 || distance > (viewDepth ?? double.PositiveInfinity)) continue;
            direction /= distance;
            var forward = !directed || InView(views[i]!, direction, distance, tolerance);
            var backward = !directed || InView(views[j]!, -direction, distance, tolerance);
            if ((!forward && !backward) || blocked(eyes[i], eyes[j])) continue;
            if (forward) neighbors[i].Add(j);
            if (backward) neighbors[j].Add(i);
        }
        var building = Progress(SolveStage.BuildingGraph, eyes.Length, checkedPairs, pairs);
        yield return building;
        var adjacency = new int[neighbors.Length][];
        for (var row = 0; row < neighbors.Length; row++)
        {
            adjacency[row] = neighbors[row].ToArray();
            if (interactive && row % 32 == 31) yield return building;
        }
        complete(VisibilityGraphData.FromOwnedAdjacency(directed, viewDepth, adjacency));
    }

    private static long PairCount(int nodes) => (long)nodes * (nodes - 1) / 2;

    private static SolveProgress Progress(SolveStage stage, int nodes, long checkedPairs, long totalPairs) =>
        new(stage, 0, nodes, 0, 0) { CheckedPairs = checkedPairs, TotalPairs = totalPairs };

    private static bool InView(IFov view, Vector3d direction, double distance, double tolerance)
    {
        if (distance > view.Depth) return false;
        const double angularEpsilon = 1e-12;
        switch (view)
        {
            case Fov2D plan:
                if (plan.IsOmnidirectional) return true;
                if (direction.X == 0 && direction.Y == 0) return false;
                var angle = Math.IEEERemainder(Math.Atan2(direction.Y, direction.X) - plan.Heading, Math.Tau);
                return Math.Abs(angle) <= plan.Angle / 2 + angularEpsilon;
            case SpatialPov spatial:
                var x = direction * spatial.Direction;
                var y = direction * Vector3d.CrossProduct(spatial.Direction, spatial.UpDirection);
                var z = direction * spatial.UpDirection;
                var azimuth = Math.Atan2(y, x);
                var elevation = Math.Atan2(z, Math.Sqrt(x * x + y * y));
                var limits = spatial.Limits;
                return elevation >= limits.MinElevation - angularEpsilon && elevation <= limits.MaxElevation + angularEpsilon &&
                    (x * x + y * y <= angularEpsilon * angularEpsilon || limits.CoversFullAzimuth ||
                     azimuth >= limits.MinAzimuth - angularEpsilon && azimuth <= limits.MaxAzimuth + angularEpsilon ||
                     Math.Abs(Math.Abs(azimuth) - Math.PI) <= angularEpsilon &&
                     (limits.MinAzimuth == -Math.PI || limits.MaxAzimuth == Math.PI));
            case ConePov cone:
                return Vector3d.VectorAngle(cone.Direction, direction) <= cone.HalfAngle + angularEpsilon;
            case Fov1D ray:
                return ray.Direction * direction > 0 &&
                    Vector3d.CrossProduct(ray.Direction, direction).Length * distance <= tolerance;
            default:
                return false;
        }
    }

    private static bool IsBlocked(Point3d a, Point3d b, List<PreparedObstacle> obstacles, double tolerance)
    {
        if (obstacles.Count == 0) return false;
        using var segment = new LineCurve(a, b);
        var direction = b - a;
        var length = direction.Length;
        direction /= length;
        var forward = new Ray3d(a, direction);
        var backward = new Ray3d(b, -direction);
        foreach (var obstacle in obstacles)
        {
            if (obstacle.AllowsPassage(a, direction)) continue;
            if (obstacle.Mesh is { } mesh)
            {
                var hit = Intersection.MeshRay(mesh, forward);
                if (hit >= 0 && hit <= length) return true;
                hit = Intersection.MeshRay(mesh, backward);
                if (hit >= 0 && hit <= length) return true;
            }
            else if (obstacle.Brep is { } brep)
            {
                var success = Intersection.CurveBrep(segment, brep, tolerance, out var overlaps, out var points);
                var hasOverlap = overlaps is { Length: > 0 };
                foreach (var curve in overlaps ?? []) curve?.Dispose();
                if (hasOverlap || points is { Length: > 0 }) return true;
                if (!success) throw new InvalidOperationException($"Could not intersect obstacle '{obstacle.ObstacleId}'.");
            }
        }
        return false;
    }
}
