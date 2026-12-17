using Galago.Core.Results;
using Rhino.Geometry;

namespace Galago.Core.Metrics;

public sealed class IsovistMetrics
{
    public IsovistMetrics(IsovistResult result, Vector3d? referenceDirection = null)
        : this(result, referenceDirection, null)
    { }

    internal IsovistMetrics(IsovistResult result, Vector3d? referenceDirection, ResultFilter? filter)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
        ReferenceDirection = referenceDirection ?? Vector3d.XAxis;
        this.filter = filter;
        Calculate();
    }

    private readonly ResultFilter? filter;
    private bool ScopeContacts => filter?.FiltersContacts == true;
    private bool MatchesStop(RayResult ray) => filter?.MatchesStop(ray) ?? ray.Hit;
    private bool MatchesRay(RayResult ray) => filter?.MatchesRay(ray) ?? (ray.Hit || ray.Passages.Count > 0);
    private int BaseRayCount => Result.Rays.Count(ray => !ray.IsRefinement);
    public IsovistResult Result { get; }
    public Vector3d ReferenceDirection { get; }
    public double? Area { get; private set; }
    public double? Perimeter { get; private set; }
    public double? MinDistance { get; private set; }
    public double? MeanDistance { get; private set; }
    public double? MaxDistance { get; private set; }
    public double? RadialSpread { get; private set; }
    public double? Circularity { get; private set; }
    public double? InverseCircularity { get; private set; }
    public double? DriftMagnitude { get; private set; }
    public double? DriftAngle { get; private set; }
    public double? ConvexDeficiency { get; private set; }
    public double? AreaMomentElongation { get; private set; }
    public double? HitRatio => ScopeContacts
        ? SafeRatio(Result.Rays.Count(ray => !ray.IsRefinement && MatchesStop(ray)), BaseRayCount)
        : SafeRatio(HitCount, RayCount);
    public int HitCount => Result.Rays.Count(MatchesStop);
    public int MissCount => ScopeContacts ? Result.Rays.Count(ray => !ray.Hit && MatchesRay(ray)) : Result.MissCount;
    public int RayCount => ScopeContacts ? Result.Rays.Count(MatchesRay) : Result.RayCount;
    public int BuildingHitCount => Result.Rays.Count(ray => MatchesStop(ray) && ray.ObstacleType == "building");
    public int TreeHitCount => Result.Rays.Count(ray => MatchesStop(ray) && ray.ObstacleType == "tree");
    public int ContactRayCount => Result.Rays.Count(ray => !ray.IsRefinement && MatchesRay(ray));
    public double? ContactRatio => SafeRatio(ContactRayCount, BaseRayCount);
    public double? BuildingBlockageRatio => BlockageRatio("building");
    public double? TreeBlockageRatio => BlockageRatio("tree");

    private double? BlockageRatio(string obstacleType) =>
        SafeRatio(Result.Rays.Count(ray => !ray.IsRefinement && MatchesStop(ray) && ray.ObstacleType == obstacleType),
            BaseRayCount);

    private void Calculate()
    {
        var distances = ScopeContacts
            ? Result.Rays.Select(filter!.FirstContactDistance).OfType<double>().ToList()
            : Result.Distances;
        if (distances.Count > 0)
        {
            MinDistance = distances.Min();
            MeanDistance = distances.Average();
            MaxDistance = distances.Max();
            var mean = MeanDistance.Value;
            RadialSpread = Math.Sqrt(distances.Sum(distance => Math.Pow(distance - mean, 2)) / distances.Count);
        }

        if (Result.Boundary is null)
            return;

        Perimeter = Result.Boundary.GetLength();
        using var area = AreaMassProperties.Compute(Result.Boundary);
        Area = area?.Area;
        if (Area is > 1e-12 && Perimeter is > 1e-12)
        {
            Circularity = 4.0 * Math.PI * Area.Value / Math.Pow(Perimeter.Value, 2);
            InverseCircularity = Math.Pow(Perimeter.Value, 2) / (4.0 * Math.PI * Area.Value);
        }

        if (area?.Centroid is { } centroid)
        {
            var drift = new Vector3d(centroid.X - Result.Eye.X, centroid.Y - Result.Eye.Y, 0.0);
            DriftMagnitude = drift.Length;
            if (DriftMagnitude > 1e-12)
                DriftAngle = SignedAngleDegrees(ReferenceDirection, drift);
        }

        var points = BoundaryPoints(Result.Boundary);
        if (points.Count < 3 || Area is null)
            return;

        var hull = ConvexHull(points);
        var hullArea = Math.Abs(SignedPolygonArea(hull));
        if (hullArea > 1e-12)
            ConvexDeficiency = (hullArea - Area.Value) / hullArea;

        AreaMomentElongation = PolygonElongation(points);
    }

    public object? Value(string metricName)
    {
        return metricName switch
        {
            "area" => Area,
            "volume" => Result.Volume,
            "perimeter" => Perimeter,
            "min_distance" => MinDistance,
            "mean_distance" => MeanDistance,
            "max_distance" => MaxDistance,
            "radial_spread" => RadialSpread,
            "circularity" => Circularity,
            "inverse_circularity" => InverseCircularity,
            "drift_magnitude" => DriftMagnitude,
            "drift_angle" => DriftAngle,
            "hit_count" => HitCount,
            "miss_count" => MissCount,
            "ray_count" => RayCount,
            "hit_ratio" => HitRatio,
            "building_hit_count" => BuildingHitCount,
            "tree_hit_count" => TreeHitCount,
            "building_blockage_ratio" => BuildingBlockageRatio,
            "tree_blockage_ratio" => TreeBlockageRatio,
            "contact_ray_count" => ContactRayCount,
            "contact_ratio" => ContactRatio,
            "hit_counts_by_obstacle_type" => Result.HitCountsByObstacleType,
            "convex_deficiency" => ConvexDeficiency,
            "area_moment_elongation" => AreaMomentElongation,
            _ => throw new ArgumentException($"Unknown metric: {metricName}", nameof(metricName))
        };
    }

    private static double? SafeRatio(double numerator, double denominator)
    {
        return Math.Abs(denominator) <= 1e-12 ? null : numerator / denominator;
    }

    private static double? SignedAngleDegrees(Vector3d reference, Vector3d target)
    {
        reference.Z = 0.0;
        target.Z = 0.0;
        if (!reference.Unitize() || !target.Unitize())
            return null;

        var delta = Math.Atan2(target.Y, target.X) - Math.Atan2(reference.Y, reference.X);
        while (delta <= -Math.PI)
            delta += 2.0 * Math.PI;
        while (delta > Math.PI)
            delta -= 2.0 * Math.PI;
        return delta * 180.0 / Math.PI;
    }

    private static List<Point3d> BoundaryPoints(Curve boundary)
    {
        if (!boundary.TryGetPolyline(out var polyline))
            return [];

        var points = polyline.ToList();
        if (points.Count > 1 && points[0].DistanceTo(points[^1]) <= 1e-9)
            points.RemoveAt(points.Count - 1);
        return points.Count >= 3 ? points : [];
    }

    private static double SignedPolygonArea(IReadOnlyList<Point3d> points)
    {
        var area = 0.0;
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var next = points[(i + 1) % points.Count];
            area += point.X * next.Y - next.X * point.Y;
        }
        return area * 0.5;
    }

    private static Point2d? PolygonCentroid(IReadOnlyList<Point3d> points)
    {
        var area = SignedPolygonArea(points);
        if (Math.Abs(area) <= 1e-12)
            return null;

        var cx = 0.0;
        var cy = 0.0;
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var next = points[(i + 1) % points.Count];
            var cross = point.X * next.Y - next.X * point.Y;
            cx += (point.X + next.X) * cross;
            cy += (point.Y + next.Y) * cross;
        }

        var scale = 1.0 / (6.0 * area);
        return new Point2d(cx * scale, cy * scale);
    }

    private static List<Point3d> ConvexHull(IReadOnlyList<Point3d> points)
    {
        var unique = points
            .GroupBy(point => (Math.Round(point.X, 9), Math.Round(point.Y, 9)))
            .Select(group => group.First())
            .OrderBy(point => point.X)
            .ThenBy(point => point.Y)
            .ToList();

        if (unique.Count <= 1)
            return unique;

        static double Cross(Point3d origin, Point3d a, Point3d b)
        {
            return (a.X - origin.X) * (b.Y - origin.Y) - (a.Y - origin.Y) * (b.X - origin.X);
        }

        var lower = new List<Point3d>();
        foreach (var point in unique)
        {
            while (lower.Count >= 2 && Cross(lower[^2], lower[^1], point) <= 0)
                lower.RemoveAt(lower.Count - 1);
            lower.Add(point);
        }

        var upper = new List<Point3d>();
        for (var i = unique.Count - 1; i >= 0; i--)
        {
            var point = unique[i];
            while (upper.Count >= 2 && Cross(upper[^2], upper[^1], point) <= 0)
                upper.RemoveAt(upper.Count - 1);
            upper.Add(point);
        }

        lower.RemoveAt(lower.Count - 1);
        upper.RemoveAt(upper.Count - 1);
        lower.AddRange(upper);
        return lower;
    }

    private static double? PolygonElongation(IReadOnlyList<Point3d> points)
    {
        var area = SignedPolygonArea(points);
        if (Math.Abs(area) <= 1e-12)
            return null;

        var centroid = PolygonCentroid(points);
        if (centroid is null)
            return null;

        var sign = area > 0 ? 1.0 : -1.0;
        var center = centroid.Value;
        var ixx = 0.0;
        var iyy = 0.0;
        var ixy = 0.0;

        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var next = points[(i + 1) % points.Count];
            var x0 = point.X - center.X;
            var y0 = point.Y - center.Y;
            var x1 = next.X - center.X;
            var y1 = next.Y - center.Y;
            var cross = sign * (x0 * y1 - x1 * y0);
            ixx += (y0 * y0 + y0 * y1 + y1 * y1) * cross;
            iyy += (x0 * x0 + x0 * x1 + x1 * x1) * cross;
            ixy += (2.0 * x0 * y0 + x0 * y1 + x1 * y0 + 2.0 * x1 * y1) * cross;
        }

        ixx /= 12.0;
        iyy /= 12.0;
        ixy /= 24.0;

        var trace = ixx + iyy;
        var determinant = ixx * iyy - ixy * ixy;
        var discriminant = Math.Max(0.0, trace * trace - 4.0 * determinant);
        var root = Math.Sqrt(discriminant);
        var major = (trace + root) * 0.5;
        var minor = (trace - root) * 0.5;
        return minor <= 1e-12 ? null : Math.Sqrt(major / minor);
    }
}
