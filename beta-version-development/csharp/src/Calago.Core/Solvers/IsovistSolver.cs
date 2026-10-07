using Calago.Core.Environment;
using Calago.Core.Fov;
using Calago.Core.Observers;
using Calago.Core.Results;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Calago.Core.Solvers;

public sealed class IsovistSolver
{
    public IsovistSolver(CalagoEnvironment environment, double tolerance = 0.001)
    {
        Environment = environment ?? throw new ArgumentNullException(nameof(environment));
        if (!double.IsFinite(tolerance) || tolerance <= 0)
            throw new ArgumentException("Tolerance must be finite and greater than zero.", nameof(tolerance));
        Tolerance = tolerance;
        ResultSet = Solve();
    }

    public CalagoEnvironment Environment { get; }
    public double Tolerance { get; }
    public IsovistResultSet ResultSet { get; }
    public IReadOnlyList<IsovistResult> Results => ResultSet.Results;

    private IsovistResultSet Solve()
    {
        var warnings = new List<string>();
        var results = new List<IsovistResult>();
        var obstacles = Environment.Obstacles.Select(obstacle => new PreparedObstacle(obstacle)).ToList();

        foreach (var observer in Environment.Observers)
        {
            if (ObserverInsideObstacle(observer, obstacles))
            {
                if (observer.ObserverSetId is not null)
                {
                    warnings.Add($"Skipped grid observer inside obstacle: {observer.ObserverId}");
                    continue;
                }

                throw new InvalidOperationException($"Point observer is inside an obstacle: {observer.ObserverId}");
            }

            var result = SolveObserver(observer, obstacles);
            results.Add(result);
            warnings.AddRange(result.Warnings);
        }

        var validCount = results.Count(result => result.Status is "valid_1d" or "valid_2d");
        var status = results.Count == 0 ? "empty" : validCount == results.Count ? "valid" : validCount == 0 ? "invalid" : "partial";
        return new IsovistResultSet(results, status, warnings);
    }

    private IsovistResult SolveObserver(IObserver observer, IReadOnlyList<PreparedObstacle> obstacles)
    {
        var fov = observer.Fov;
        if (fov is null)
            return new IsovistResult(observer, null, null, [], "invalid", ["observer has no fov"]);

        var rays = fov.Directions.Select(direction => FirstHit(observer.Eye, direction, fov.Depth, obstacles)).ToList();
        if (fov.Kind == FovKind.OneDimensional)
            return new IsovistResult(observer, fov, null, rays, "valid_1d");

        var boundary = MakeBoundary(observer, fov, rays);
        return new IsovistResult(observer, fov, boundary, rays, "valid_2d");
    }

    private Curve? MakeBoundary(IObserver observer, IFov fov, IReadOnlyList<RayResult> rays)
    {
        if (rays.Count == 0)
            return null;

        var polyline = new Polyline();
        if (fov is Fov2D { IsDirectional: true })
            polyline.Add(observer.Eye);

        foreach (var ray in rays)
            polyline.Add(ray.EndPoint);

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
        var curve = new LineCurve(line);
        Point3d? closestPoint = null;
        double? closestDistance = null;
        PreparedObstacle? closestObstacle = null;

        foreach (var obstacle in obstacles)
        {
            if (obstacle.Brep is not null)
            {
                var hitPoints = CurveBrepHits(curve, obstacle.Brep);
                foreach (var point in hitPoints)
                    TrySetClosest(point, obstacle);
            }
            else if (obstacle.Mesh is not null)
            {
                var ray = new Ray3d(origin, unit);
                var distance = Intersection.MeshRay(obstacle.Mesh, ray);
                if (distance >= 0 && distance <= depth)
                    TrySetClosest(ray.PointAt(distance), obstacle);
            }
        }

        if (closestPoint is null || closestDistance is null || closestObstacle is null)
        {
            return new RayResult
            {
                Ray = line,
                EndPoint = end,
                Distance = depth,
                Hit = false
            };
        }

        return new RayResult
        {
            Ray = new Line(origin, closestPoint.Value),
            EndPoint = closestPoint.Value,
            Distance = closestDistance.Value,
            Hit = true,
            HitPoint = closestPoint.Value,
            ObstacleId = closestObstacle.ObstacleId,
            ObstacleType = closestObstacle.ObstacleType
        };

        void TrySetClosest(Point3d point, PreparedObstacle obstacle)
        {
            var distance = origin.DistanceTo(point);
            if (distance > depth)
                return;
            if (closestDistance is not null && distance >= closestDistance)
                return;
            closestPoint = point;
            closestDistance = distance;
            closestObstacle = obstacle;
        }
    }

    private IEnumerable<Point3d> CurveBrepHits(LineCurve curve, Brep brep)
    {
        var hits = new List<Point3d>();
        if (Intersection.CurveBrep(curve, brep, Tolerance, out var overlapCurves, out var points))
        {
            hits.AddRange(points);
            hits.AddRange(overlapCurves.Select(curveHit => curveHit.PointAtStart));
            hits.AddRange(overlapCurves.Select(curveHit => curveHit.PointAtEnd));
        }
        return hits;
    }

    private bool ObserverInsideObstacle(IObserver observer, IReadOnlyList<PreparedObstacle> obstacles)
    {
        foreach (var obstacle in obstacles)
        {
            if (obstacle.Brep?.IsPointInside(observer.Eye, Tolerance, true) == true)
                return true;
            if (obstacle.Mesh?.IsPointInside(observer.Eye, Tolerance, true) == true)
                return true;
        }

        return false;
    }
}
