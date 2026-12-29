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
        IsovistResultSet? result = null;
        foreach (var update in SolveSteps(Environment, Options, value => result = value,
                     interactive: false, report: progress is not null))
            progress?.Invoke(update);
        ResultSet = result!;
    }

    public GalagoEnvironment Environment { get; }
    public SolverOptions Options { get; }
    public IsovistResultSet ResultSet { get; }
    public IReadOnlyList<IsovistResult> Results => ResultSet.Results;

    internal static IEnumerable<SolveProgress> SolveSteps(GalagoEnvironment environment, SolverOptions options,
        Action<IsovistResultSet> complete, bool interactive = true, bool report = true)
    {
        foreach (var update in new IsovistCalculation(environment, options, interactive, report).Solve(complete))
            yield return update;
    }
}

internal sealed class IsovistCalculation(GalagoEnvironment environment, SolverOptions options, bool interactive, bool report)
{
    private const int BoundaryCheckpoint = 32;
    private double Tolerance => options.IntersectionTolerance;
    private readonly long totalRays = report
        ? environment.Observers.Sum(observer => (long)(observer.SampledFov?.Directions.Count ?? 0)) : 0;
    private long tracedRays;
    private long refinementProbes;
    private int completedObservers;
    private bool hasBreps;

    internal IEnumerable<SolveProgress> Solve(Action<IsovistResultSet> complete)
    {
        if (report) yield return Progress(SolveStage.Preparing);
        var obstacles = new List<PreparedObstacle>();
        var results = new List<IsovistResult>();
        var delivered = false;
        try
        {
            foreach (var source in environment.Obstacles)
            for (var index = 0; index < source.Parts.Count; index++)
            {
                obstacles.Add(new PreparedObstacle(source, index));
                if (interactive) yield return Progress(SolveStage.Preparing);
            }
            hasBreps = obstacles.Any(item => item.Brep is not null);

            var warnings = new List<string>();
            foreach (var observer in environment.Observers)
            {
                foreach (var update in SolveObserver(observer, obstacles, results.Add))
                    yield return update;
                warnings.AddRange(results[^1].Warnings);
                completedObservers++;
                if (report) yield return Progress(SolveStage.Tracing);
            }

            var validCount = results.Count(result => result.Status is "valid_1d" or "valid_2d" or "valid_3d");
            var status = results.Count == 0 ? "empty" : validCount == results.Count ? "valid" : validCount == 0 ? "invalid" : "partial";
            var grids = environment.ObserverSources.OfType<ICellObserverSource>().ToArray();
            complete(new IsovistResultSet(results, status, warnings, environment.ExcludedObserverIds)
            {
                ExcludedEyes = grids.SelectMany(g => g.Observers).Where(o => environment.ExcludedObserverIds.Contains(o.ObserverId))
                    .ToDictionary(o => o.ObserverId, o => o.Eye, StringComparer.Ordinal),
                Grids = grids.Select(grid => new ResultGrid(grid.GridId, grid.Cells.ToArray(), grid.SampledFov?.Fov.Kind)).ToArray()
            });
            delivered = true;
        }
        finally
        {
            foreach (var obstacle in obstacles) obstacle.Dispose();
            if (!delivered)
                foreach (var result in results)
                {
                    result.Boundary?.Dispose();
                    result.BoundaryMesh?.Dispose();
                }
        }
    }

    private SolveProgress Progress(SolveStage stage) =>
        new(stage, completedObservers, environment.Observers.Count, tracedRays, totalRays)
        { RefinementProbes = refinementProbes };

    private IEnumerable<SolveProgress> SolveObserver(IObserver observer, IReadOnlyList<PreparedObstacle> obstacles,
        Action<IsovistResult> complete)
    {
        var sampled = observer.SampledFov;
        if (sampled is null)
        {
            complete(new IsovistResult(observer, null, null, [], "invalid",
                [$"Observer {observer.ObserverId}: no sampled field of view. Connect Sample FOV."]));
            yield break;
        }

        var fov = sampled.Fov;
        if (report) yield return Progress(SolveStage.Tracing);
        var rays = new List<RayResult>(sampled.Directions.Count);
        foreach (var direction in sampled.Directions)
        {
            rays.Add(Trace(direction));
            tracedRays++;
            if (report && (interactive || tracedRays % 32 == 0 || tracedRays == totalRays))
                yield return Progress(SolveStage.Tracing);
        }
        if (fov.Kind == FovKind.OneDimensional)
        {
            complete(new IsovistResult(observer, fov, null, rays, "valid_1d"));
            yield break;
        }

        if (fov.Kind == FovKind.ThreeDimensional)
        {
            if (report) yield return Progress(SolveStage.BuildingBoundary);
            foreach (var _ in SpatialIsovistBoundary.BuildSteps(sampled, rays, observer.Eye, BuildSpatialResult, interactive))
                yield return Progress(SolveStage.BuildingBoundary);
            yield break;
        }

        if (options.RefineBoundary && fov is Fov2D horizontal)
        {
            if (report)
            {
                yield return Progress(SolveStage.Refining);
                var previousProbes = refinementProbes;
                foreach (var probes in HorizontalBoundaryRefiner.RefineSteps(horizontal, rays, options,
                             Trace, value => rays = value, interactive))
                {
                    refinementProbes = previousProbes + probes;
                    yield return Progress(SolveStage.Refining);
                }
            }
            else rays = HorizontalBoundaryRefiner.Refine(horizontal, rays, options, Trace);
        }

        if (report) yield return Progress(SolveStage.BuildingBoundary);
        foreach (var _ in MakeBoundarySteps(observer, fov, rays, BuildPlanarResult))
            yield return Progress(SolveStage.BuildingBoundary);

        RayResult Trace(Vector3d direction) => FirstHit(observer.Eye, direction, fov.Depth, obstacles);

        void BuildSpatialResult(Mesh? mesh, double? volume) => complete(mesh is null
            ? new IsovistResult(observer, fov, null, rays, "invalid_3d",
                [$"Observer {observer.ObserverId}: could not build a closed spatial boundary from {rays.Count} rays. Check sampling and View Depth."])
            : new IsovistResult(observer, fov, null, rays, "valid_3d") { BoundaryMesh = mesh, Volume = volume });

        void BuildPlanarResult(Curve? boundary, int vertices, int invalidRay)
        {
            var delivered = false;
            try
            {
                using var area = boundary is null ? null : AreaMassProperties.Compute(boundary);
                var addedRays = rays.Count - sampled.Directions.Count;
                var valid = area is not null && double.IsFinite(area.Area) && area.Area > Tolerance * Tolerance;
                var result = valid
                    ? new IsovistResult(observer, fov, boundary, rays, "valid_2d") { RefinementRayCount = addedRays }
                    : new IsovistResult(observer, fov, boundary, rays, "invalid_2d",
                        [BoundaryDiagnostic.Describe(observer, rays, vertices, invalidRay, boundary is not null, area?.Area, Tolerance)])
                    { RefinementRayCount = addedRays };
                complete(result);
                delivered = true;
            }
            finally
            {
                if (!delivered) boundary?.Dispose();
            }
        }
    }

    private IEnumerable<int> MakeBoundarySteps(IObserver observer, IFov fov, IReadOnlyList<RayResult> rays,
        Action<Curve?, int, int> complete)
    {
        if (rays.Count == 0)
        {
            complete(null, 0, -1);
            yield break;
        }

        var polyline = new Polyline();
        if (fov is Fov2D { IsDirectional: true })
            polyline.Add(observer.Eye);

        for (var i = 0; i < rays.Count; i++)
        {
            var ray = rays[i];
            if (!ray.EndPoint.IsValid)
            {
                complete(null, polyline.Count, i);
                yield break;
            }
            if (polyline.Count == 0 || polyline[^1].DistanceTo(ray.EndPoint) > Tolerance)
                polyline.Add(ray.EndPoint);
            if (interactive && i % BoundaryCheckpoint == BoundaryCheckpoint - 1) yield return i + 1;
        }

        if (polyline.Count > 1 && polyline[^1].DistanceTo(polyline[0]) <= Tolerance)
            polyline.RemoveAt(polyline.Count - 1);
        var vertices = polyline.Count;
        if (vertices < 3)
        {
            complete(null, vertices, -1);
            yield break;
        }

        polyline.Add(polyline[0]);
        complete(polyline.ToNurbsCurve(), vertices, -1);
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
