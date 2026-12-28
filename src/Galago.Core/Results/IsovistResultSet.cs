using Galago.Core.Observers;
using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Results;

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
    public Guid? RunId { get; internal set; }
    public VisibilityGraphData? Graph { get; internal init; }
    public List<string> Warnings { get; }
    public IReadOnlyDictionary<string, Point3d> ExcludedEyes { get; internal init; } = new Dictionary<string, Point3d>();
    public IReadOnlySet<string> ExcludedObserverIds { get; }
    public IReadOnlyList<ResultGrid> Grids { get; internal init; } = [];
    public int Count => Results.Count;
    public IReadOnlyList<Curve> Boundaries => Results.Where(result => result.Boundary is not null).Select(result => result.Boundary!).ToList();
    public IReadOnlyList<string> ObserverIds => Results.Select(result => result.ObserverId).ToList();
    public IReadOnlyList<string> Statuses => Results.Select(result => result.Status).ToList();

    public override string ToString() => Graph is { } graph
        ? $"Visibility Graph ({Count} nodes, {graph.EdgeCount} edges)"
        : $"IsovistResultSet(count={Count}, status={Status})";
}

public sealed record ResultGrid(string GridId, IReadOnlyList<GridCell> Cells, FovKind? Kind = null);
