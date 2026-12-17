namespace Galago.Core.Results;

[Flags]
public enum HitClass { Opaque = 1, Transparent = 2, Plant = 4 }

public sealed class ResultFilter
{
    private const HitClass AllClasses = HitClass.Opaque | HitClass.Transparent | HitClass.Plant;
    private readonly HashSet<string> obstacleIds;
    private readonly HashSet<string> observerIds;
    private readonly HitClass hitClasses;

    public ResultFilter(HitClass hitClasses, IEnumerable<string>? obstacleIds, IEnumerable<string>? observerIds)
    {
        if ((hitClasses & ~AllClasses) != 0) throw new ArgumentException("Choose Opaque, Transparent or Plant.");
        this.hitClasses = hitClasses == 0 ? AllClasses : hitClasses;
        this.obstacleIds = IdSet(obstacleIds);
        this.observerIds = IdSet(observerIds);
    }

    public bool FiltersContacts => hitClasses != AllClasses || obstacleIds.Count > 0;
    public bool FiltersObservers => observerIds.Count > 0;
    public bool IncludesObserver(string id) => !FiltersObservers || observerIds.Contains(id);

    public bool MatchesStop(RayResult ray) => ray.Hit && Matches(ray.ObstacleId,
        ray.ObstacleType == "tree" ? HitClass.Plant : HitClass.Opaque);

    public bool MatchesPassage(RayPassage passage) => Matches(passage.ObstacleId,
        passage.ObstacleType == "tree" ? HitClass.Plant : HitClass.Transparent);

    public bool MatchesRay(RayResult ray) => MatchesStop(ray) || ray.Passages.Any(MatchesPassage);

    internal double? FirstContactDistance(RayResult ray)
    {
        foreach (var passage in ray.Passages)
            if (MatchesPassage(passage)) return passage.Distance;
        return MatchesStop(ray) ? ray.Distance : null;
    }

    private bool Matches(string? id, HitClass kind) =>
        (hitClasses & kind) != 0 && (obstacleIds.Count == 0 || (id is not null && obstacleIds.Contains(id)));

    private static HashSet<string> IdSet(IEnumerable<string>? ids) =>
        (ids ?? []).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).ToHashSet(StringComparer.Ordinal);

    public override string ToString() => $"Result Filter ({hitClasses}, {obstacleIds.Count} obstacle IDs, {observerIds.Count} observer IDs)";
}
