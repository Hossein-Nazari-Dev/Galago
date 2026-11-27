using Rhino.Geometry;

namespace Calago.Core.Results;

public sealed class IsovistResultSet
{
    public IsovistResultSet(IEnumerable<IsovistResult>? results = null, string status = "valid", IEnumerable<string>? warnings = null)
        : this(results, status, warnings, [])
    {
    }

    public IsovistResultSet(IEnumerable<IsovistResult>? results, string status, IEnumerable<string>? warnings,
        IEnumerable<string> excludedObserverIds)
    {
        Results = (results ?? []).ToList();
        Status = status;
        Warnings = (warnings ?? []).ToList();
        ExcludedObserverIds = excludedObserverIds.ToHashSet(StringComparer.Ordinal);
    }

    public List<IsovistResult> Results { get; }
    public string Status { get; }
    public List<string> Warnings { get; }
    public IReadOnlySet<string> ExcludedObserverIds { get; }
    public int Count => Results.Count;
    public IReadOnlyList<Curve> Boundaries => Results.Where(result => result.Boundary is not null).Select(result => result.Boundary!).ToList();
    public IReadOnlyList<Line> Rays => Results.SelectMany(result => result.Rays.Select(ray => ray.Ray)).ToList();
    public IReadOnlyList<string> ObserverIds => Results.Select(result => result.ObserverId).ToList();
    public IReadOnlyList<string> Statuses => Results.Select(result => result.Status).ToList();

    public override string ToString() => $"IsovistResultSet(count={Count}, status={Status})";
}
