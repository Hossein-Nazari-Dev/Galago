using Galago.Core.Observers;
using Galago.Core.Results;
using static System.FormattableString;

namespace Galago.Core.Solvers;

internal static class BoundaryDiagnostic
{
    internal static string Describe(IObserver observer, IReadOnlyList<RayResult> rays, int vertices,
        int invalidRay, bool hasCurve, double? area, double tolerance)
    {
        var reason = rays.Count == 0 ? "No rays. Check Sample FOV."
            : invalidRay >= 0 ? $"Invalid endpoint on ray {invalidRay}. Check obstacle geometry."
            : vertices < 3 ? Invariant($"Too few vertices after merging adjacent points (remaining {vertices}, tolerance {tolerance:G6}). Check eye clearance and ray spacing.")
            : !hasCurve ? "Rhino could not construct a boundary curve. Check coincident vertices."
            : area is null ? "Rhino could not compute area. Inspect the boundary for overlaps or self-intersections."
            : !double.IsFinite(area.Value) ? "Area is not finite. Check coordinates and model scale."
            : Invariant($"Area {area.Value:G9} is at or below tolerance squared ({tolerance * tolerance:G9}). Check model scale and clearance.");
        var eye = observer.Eye;
        return Invariant($"Observer {observer.ObserverId} | Eye ({eye.X:G10}, {eye.Y:G10}, {eye.Z:G10}) | {rays.Count} rays, {rays.Count(r => r.Hit)} hits, {vertices} vertices. {reason}");
    }
}
