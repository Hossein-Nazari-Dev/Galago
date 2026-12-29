namespace Galago.Core.Solvers;

internal enum SolveStage
{
    Preparing,
    Tracing,
    Refining,
    BuildingBoundary,
    CheckingPairs,
    BuildingGraph
}

internal readonly record struct SolveProgress(
    SolveStage Stage, int CompletedObservers, int TotalObservers, long TracedRays, long TotalRays)
{
    public long CheckedPairs { get; init; }
    public long TotalPairs { get; init; }
    public long RefinementProbes { get; init; }
}
