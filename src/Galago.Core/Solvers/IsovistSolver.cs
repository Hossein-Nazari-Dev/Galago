using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Galago.Core.Obstacles;
using Galago.Core.Results;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Galago.Core.Solvers;

public sealed class IsovistSolver
{
    public IsovistSolver(GalagoEnvironment environment, SolverOptions? options = null)
        : this(environment, options, null)
    {
    }

    internal IsovistSolver(GalagoEnvironment environment, SolverOptions? options, Action<SolveProgress>? progress)
    {
        Environment = environment ?? throw new ArgumentNullException(nameof(environment));
        Options = options ?? SolverOptions.Default;
        this.progress = progress;
        if (progress is not null)
            totalRays = Environment.Observers.Sum(observer => (long)(observer.SampledFov?.Directions.Count ?? 0));
        ResultSet = Solve();
    }

    public GalagoEnvironment Environment { get; }
    public SolverOptions Options { get; }
    private double Tolerance => Options.IntersectionTolerance;
    private readonly Action<SolveProgress>? progress;
    private readonly long totalRays;
    private long tracedRays;
    private int completedObservers;
    public IsovistResultSet ResultSet { get; }
    public IReadOnlyList<IsovistResult> Results => ResultSet.Results;

    private IsovistResultSet Solve()
    {
        Report(SolveStage.Preparing);
        var obstacles = new List<PreparedObstacle>();
        try
        {
            foreach (var source in Environment.Obstacles)
            for (var index = 0; index < source.Parts.Count; index++)
                obstacles.Add(new PreparedObstacle(source, index));
            hasBreps = obstacles.Any(item => item.Brep is not null);
            return SolvePrepared(obstacles);
        }
        finally
        {
            foreach (var obstacle in obstacles) obstacle.Dispose();
        }
    }

    private bool hasBreps;

    private IsovistResultSet SolvePrepared(IReadOnlyList<PreparedObstacle> obstacles)
    {
        var warnings = new List<string>();
        var results = new List<IsovistResult>();
        foreach (var observer in Environment.Observers)
        {
            var result = SolveObserver(observer, obstacles);
            results.Add(result);
            warnings.AddRange(result.Warnings);
            completedObservers++;
            Report(SolveStage.Tracing);
        }

        var validCount = results.Count(result => result.Status is "valid_1d" or "valid_2d" or "valid_3d");
        var status = results.Count == 0 ? "empty" : validCount == results.Count ? "valid" : validCount == 0 ? "invalid" : "partial";
        return new IsovistResultSet(results, status, warnings, Environment.ExcludedObserverIds)
        {
            ExcludedEyes = Environment.ObserverSources.OfType<ICellObserverSource>().SelectMany(g => g.Observers)
                .Where(o => Environment.ExcludedObserverIds.Contains(o.ObserverId))
                .ToDictionary(o => o.ObserverId, o => o.Eye, StringComparer.Ordinal),
            Grids = Environment.ObserverSources.OfType<ICellObserverSource>()
                .Select(grid => new ResultGrid(grid.GridId, grid.Cells.ToArray(), grid.SampledFov?.Fov.Kind)).ToArray()
        };
    }

    private void Report(SolveStage stage) =>
        progress?.Invoke(new SolveProgress(stage, completedObservers, Environment.Observers.Count, tracedRays, totalRays));

    private IsovistResult SolveObserver(IObserver observer, IReadOnlyList<PreparedObstacle> obstacles)
    {
        var sampled = observer.SampledFov;
        if (sampled is null)
            return new IsovistResult(observer, null, null, [], "invalid", [$"Observer {observer.ObserverId}: no sampled field of view. Connect Sample FOV."]);

        var fov = sampled.Fov;
        Report(SolveStage.Tracing);
        var rays = new List<RayResult>(sampled.Directions.Count);
        foreach (var direction in sampled.Directions)
        {
            rays.Add(FirstHit(observer.Eye, direction, fov.Depth, obstacles));
            if (progress is not null && (++tracedRays % 32 == 0 || tracedRays == totalRays))
                Report(SolveStage.Tracing);
        }
        if (fov.Kind == FovKind.OneDimensional)
            return new IsovistResult(observer, fov, null, rays, "valid_1d");

        if (fov.Kind == FovKind.ThreeDimensional)
        {
            Report(SolveStage.BuildingBoundary);
            var (mesh, volume) = SpatialIsovistBoundary.Build(sampled, rays, observer.Eye);
            return mesh is null
                ? new IsovistResult(observer, fov, null, rays, "invalid_3d",
                    [$"Observer {observer.ObserverId}: could not build a closed spatial boundary from {rays.Count} rays. Check sampling and View Depth."])
                : new IsovistResult(observer, fov, null, rays, "valid_3d")
                {
                    BoundaryMesh = mesh,
                    Volume = volume
                };
        }

        if (Options.RefineBoundary && fov is Fov2D horizontal)
        {
            Report(SolveStage.Refining);
            rays = HorizontalBoundaryRefiner.Refine(horizontal, rays, Options,
                direction =>
                {
                    var ray = FirstHit(observer.Eye, direction, fov.Depth, obstacles);
                    Report(SolveStage.Refining);
                    return ray;
                });
        }

        Report(SolveStage.BuildingBoundary);
        var boundary = MakeBoundary(observer, fov, rays, out var vertices, out var invalidRay);
        using var area = boundary is null ? null : AreaMassProperties.Compute(boundary);
        if (area is null || !double.IsFinite(area.Area) || area.Area <= Tolerance * Tolerance)
            return new IsovistResult(observer, fov, boundary, rays, "invalid_2d",
                [BoundaryDiagnostic.Describe(observer, rays, vertices, invalidRay, boundary is not null, area?.Area, Tolerance)])
            { RefinementRayCount = rays.Count - sampled.Directions.Count };
        return new IsovistResult(observer, fov, boundary, rays, "valid_2d")
        { RefinementRayCount = rays.Count - sampled.Directions.Count };
    }

    private Curve? MakeBoundary(IObserver observer, IFov fov, IReadOnlyList<RayResult> rays,
        out int vertices, out int invalidRay)
    {
        vertices = 0;
        invalidRay = -1;
        if (rays.Count == 0)
            return null;

        var polyline = new Polyline();
        if (fov is Fov2D { IsDirectional: true })
            polyline.Add(observer.Eye);

        for (var i = 0; i < rays.Count; i++)
        {
            var ray = rays[i];
            if (!ray.EndPoint.IsValid)
            {
                invalidRay = i;
                vertices = polyline.Count;
                return null;
            }
            if (polyline.Count == 0 || polyline[^1].DistanceTo(ray.EndPoint) > Tolerance)
                polyline.Add(ray.EndPoint);
        }

        if (polyline.Count > 1 && polyline[^1].DistanceTo(polyline[0]) <= Tolerance)
            polyline.RemoveAt(polyline.Count - 1);
        vertices = polyline.Count;
        if (vertices < 3)
            return null;

        polyline.Add(polyline[0]);
        return polyline.ToNurbsCurve();
    }

    private RayResult FirstHit(Point3d origin, Vector3d direction, double depth, IReadOnlyList<PreparedObstacle> obstacles)
    {
        var unit = direction;
        if (!unit.Unitize())
            throw new ArgumentException("Ray direction is invalid.", nameof(direction));

        var end = origin + unit * depth;
        var line = new Line(origin, end);
        using var curve = hasBreps ? new LineCurve(line) : null;
        var closestPoint = end;
        var closestDistance = depth;
        PreparedObstacle? closestObstacle = null;
        List<RayPassage>? passages = null;
        var ray = new Ray3d(origin, unit);

        foreach (var obstacle in obstacles)
        {
            var partDistance = double.PositiveInfinity;
            var partPoint = Point3d.Unset;
            if (obstacle.Brep is not null)
            {
                var hitPoints = CurveBrepHits(curve!, obstacle.Brep);
                foreach (var point in hitPoints)
                {
                    var distance = origin.DistanceTo(point);
                    if (distance >= partDistance) continue;
                    partDistance = distance;
                    partPoint = point;
                }
            }
            else if (obstacle.Mesh is not null)
            {
                var distance = Intersection.MeshRay(obstacle.Mesh, ray);
                if (distance >= 0)
                {
                    partDistance = distance;
                    partPoint = ray.PointAt(distance);
                }
            }

            if (partDistance > closestDistance) continue;
            if (obstacle.AllowsPassage(origin, unit))
            {
                (passages ??= []).Add(new RayPassage(obstacle.ObstacleId, obstacle.ObstacleType,
                    obstacle.PartIndex, partPoint, partDistance, obstacle.Transmission));
                continue;
            }
            if (closestObstacle is not null && partDistance >= closestDistance) continue;
            closestDistance = partDistance;
            closestPoint = partPoint;
            closestObstacle = obstacle;
        }

        var crossed = passages?.Where(p => closestObstacle is null || p.Distance < closestDistance)
            .OrderBy(p => p.Distance).ThenBy(p => p.ObstacleId, StringComparer.Ordinal).ThenBy(p => p.PartIndex).ToArray() ?? [];
        return new RayResult
        {
            Ray = new Line(origin, closestPoint),
            EndPoint = closestPoint,
            Distance = closestDistance,
            Hit = closestObstacle is not null,
            HitPoint = closestObstacle is null ? null : closestPoint,
            ObstacleId = closestObstacle?.ObstacleId,
            ObstacleType = closestObstacle?.ObstacleType,
            Passages = crossed,
            TouchesPorousObstacle = closestObstacle?.IsPorous == true || crossed.Any(p => p.Transmission < 1)
        };
    }

    private IEnumerable<Point3d> CurveBrepHits(LineCurve curve, Brep brep)
    {
        var hits = new List<Point3d>();
        var success = Intersection.CurveBrep(curve, brep, Tolerance, out var overlaps, out var points);
        if (success && points is not null)
            hits.AddRange(points);
        foreach (var overlap in overlaps ?? [])
        {
            using (overlap)
            {
                if (!success || overlap is null) continue;
                hits.Add(overlap.PointAtStart);
                hits.Add(overlap.PointAtEnd);
            }
        }
        return hits;
    }
}
