namespace Galago.Core.Solvers;

internal enum SolveStage
{
    Preparing,
    Tracing,
    Refining,
    BuildingBoundary
}

internal readonly record struct SolveProgress(
    SolveStage Stage, int CompletedObservers, int TotalObservers, long TracedRays, long TotalRays);
