using Galago.Core.Fov;
using Galago.Core.Results;
using Rhino.Geometry;

namespace Galago.Core.Solvers;

internal static class HorizontalBoundaryRefiner
{
    private const int MaxProbeCount = 1_000_000;

    internal static List<RayResult> Refine(Fov2D fov, IReadOnlyList<RayResult> rays,
        SolverOptions options, Func<Vector3d, RayResult> trace)
    {
        List<RayResult>? result = null;
        foreach (var _ in RefineSteps(fov, rays, options, trace, value => result = value, interactive: false)) { }
        return result!;
    }

    internal static IEnumerable<int> RefineSteps(Fov2D fov, IReadOnlyList<RayResult> rays,
        SolverOptions options, Func<Vector3d, RayResult> trace, Action<List<RayResult>> complete, bool interactive)
    {
        if (rays.Count < 2)
        {
            complete(rays.ToList());
            yield break;
        }

        var steps = fov.IsOmnidirectional ? rays.Count : rays.Count - 1;
        var refined = new List<RayResult>(rays.Count);
        var probeCount = 0;
        for (var i = 0; i < rays.Count; i++)
        {
            var left = rays[i];
            refined.Add(left);
            if (i + 1 == rays.Count && fov.IsDirectional)
                break;

            var right = rays[(i + 1) % rays.Count];
            foreach (var checkpoint in RefineInterval(i / (double)steps, left, (i + 1) / (double)steps, right))
                yield return checkpoint;
            if (interactive && i % 32 == 31) yield return probeCount;
        }

        complete(refined);

        IEnumerable<int> RefineInterval(double start, RayResult left, double end, RayResult right)
        {
            if ((!left.Hit && !right.Hit) || left.TouchesPorousObstacle || right.TouchesPorousObstacle ||
                (end - start) * fov.Angle <= options.AngularThreshold * (1 + 1e-12))
                yield break;

            var middle = (start + end) / 2;
            if (middle == start || middle == end)
                yield break;

            if (++probeCount > MaxProbeCount)
                throw new ArgumentException("Refinement exceeds the sample budget. Increase Angular Threshold or Chord Error.");

            var ray = trace(fov.DirectionAt(middle));
            yield return probeCount;
            if (ray.TouchesPorousObstacle) yield break;
            if (!DifferentHit(left, ray) && !DifferentHit(ray, right) &&
                DistanceToChord(ray.EndPoint, left.EndPoint, right.EndPoint) <= options.ChordError)
                yield break;

            foreach (var checkpoint in RefineInterval(start, left, middle, ray))
                yield return checkpoint;
            ray.IsRefinement = true;
            refined.Add(ray);
            foreach (var checkpoint in RefineInterval(middle, ray, end, right))
                yield return checkpoint;
        }
    }

    private static bool DifferentHit(RayResult first, RayResult second) =>
        first.Hit != second.Hit || (first.Hit &&
            (first.ObstacleId != second.ObstacleId || first.ObstacleType != second.ObstacleType));

    private static double DistanceToChord(Point3d point, Point3d start, Point3d end)
    {
        var chord = end - start;
        var lengthSquared = chord.SquareLength;
        if (lengthSquared <= 0)
            return point.DistanceTo(start);

        var offset = point - start;
        var fraction = Math.Clamp((offset * chord) / lengthSquared, 0, 1);
        return point.DistanceTo(start + fraction * chord);
    }
}
