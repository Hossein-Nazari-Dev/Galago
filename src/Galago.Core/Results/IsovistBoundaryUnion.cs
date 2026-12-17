using Rhino.Geometry;

namespace Galago.Core.Results;

public static class IsovistBoundaryUnion
{
    public static IReadOnlyList<Curve> Merge(IsovistResultSet results, double tolerance, out List<double> failedElevations) =>
        Merge(results.Results, tolerance, out failedElevations);

    internal static IReadOnlyList<Curve> Merge(IEnumerable<IsovistResult> results, double tolerance, out List<double> failedElevations)
    {
        failedElevations = [];
        var merged = new List<Curve>();
        // Horizontal rays and the closing segment of each boundary lie at the eye elevation.
        var groups = results
            .Where(result => result.Status == "valid_2d" && result.Boundary is not null)
            .GroupBy(result => result.Eye.Z)
            .OrderBy(group => group.Key);

        foreach (var group in groups)
        {
            var boundaries = group.Select(result => result.Boundary!).ToArray();
            if (boundaries.Length == 1)
            {
                merged.Add(boundaries[0]);
                continue;
            }

            var union = Curve.CreateBooleanUnion(boundaries, tolerance);
            if (union is { Length: > 0 } && union.All(curve => curve.IsClosed && curve.IsValid))
                merged.AddRange(union);
            else
                failedElevations.Add(group.Key);
        }

        return merged;
    }
}
