using System.IO;
using System.Text;
using Galago.Core.Environment;
using Galago.Core.Results;
using Galago.Core.Solvers;
using static System.FormattableString;

namespace Galago.Grasshopper.Scenes;

internal static class SimulationLog
{
    private const string Header = "Galago simulation log | v1";
    private static readonly object Gate = new();
    private static string Line(string text) => text.Replace('\r', ' ').Replace('\n', ' ');

    internal static string? Append(string folder, GalagoEnvironment scene, string solver, SolverOptions options,
        IsovistResultSet? results, double milliseconds, Exception? failure, Guid? runId)
    {
        try
        {
            var path = Path.Combine(folder, "simulation.log");
            var report = Format(scene, solver, options, results, milliseconds, failure, runId);
            lock (Gate)
            {
                if (File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint) ||
                    File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException("Log links are not supported.");
                using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
                var header = Encoding.UTF8.GetBytes(Header + Environment.NewLine);
                if (file.Length == 0) file.Write(header);
                else
                {
                    var existing = new byte[header.Length];
                    if (file.Read(existing) != header.Length || !existing.SequenceEqual(header))
                        throw new IOException("Existing simulation.log does not belong to Galago.");
                }
                file.Seek(0, SeekOrigin.End);
                file.Write(Encoding.UTF8.GetBytes(report));
            }
            return null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return $"Cannot append simulation.log in {folder}. {ex.Message}";
        }
    }

    internal static bool IsSevere(Exception e) => e is not (ArgumentException or InvalidOperationException);

    private static string Format(GalagoEnvironment scene, string solver, SolverOptions options,
        IsovistResultSet? results, double milliseconds, Exception? failure, Guid? runId)
    {
        var warnings = scene.ClearanceWarnings.Concat(results?.Warnings ?? []).Distinct().ToList();
        if (results?.Count == 0) warnings.Add("No valid observers to solve.");
        var severe = failure is not null && IsSevere(failure);
        var b = new StringBuilder();
        b.AppendLine().AppendLine(new string('=', 72));
        b.AppendLine(Invariant($"{DateTimeOffset.Now:O} | {Line(scene.SceneName)} | {Line(solver)} | {results?.Status ?? "failed"} | {milliseconds:F2} ms"));
        if (runId is Guid id) b.AppendLine($"Run ID: {id:D}");
        b.AppendLine($"Units: {scene.Units} | Active eyes: {scene.Observers.Count} | Excluded: {scene.ExcludedObserverIds.Count} | Obstacles: {scene.Obstacles.Count}");
        b.AppendLine(Invariant($"Clearance | All eyes to obstacles: {scene.Options.ObstacleClearance:G9} | Grid boundary: {scene.Options.BoundaryClearance:G9}"));
        foreach (var group in scene.Exclusions.GroupBy(pair => pair.Value))
            b.AppendLine($"Excluded by {group.Key} ({group.Count()}): {string.Join(", ", group.Select(pair => Line(pair.Key)))}");
        b.AppendLine(Invariant($"Contact tolerance: {GalagoEnvironment.ContactTolerance:G9} | Intersection tolerance: {options.IntersectionTolerance:G9}"));
        b.AppendLine(Invariant($"Refine Boundary: {options.RefineBoundary} | Chord Error: {options.ChordError:G9} | Angular Threshold: {options.AngularThreshold:G9} rad"));
        if (results is not null)
        {
            b.AppendLine(results.Graph is { } graph
                ? $"Graph nodes: {results.Count} | Edges: {graph.EdgeCount} | Directed: {graph.Directed}"
                : $"Observer rows: {results.Count} | Rays: {results.Results.Sum(r => (long)r.RayCount)}");
        }
        b.AppendLine($"[WARNING] {warnings.Count}");
        foreach (var warning in warnings) b.AppendLine("  " + Line(warning));
        b.AppendLine($"[ERROR] {(failure is not null && !severe ? 1 : 0)}");
        if (failure is not null && !severe) b.AppendLine("  " + Line(failure.Message));
        b.AppendLine($"[SEVERE ERROR] {(severe ? 1 : 0)}");
        if (severe) b.AppendLine(failure!.ToString());
        if (results is null) return b.ToString();

        foreach (var result in results.Results.Where(r => r.Status.StartsWith("invalid", StringComparison.Ordinal)))
        {
            var eye = result.Eye;
            b.AppendLine(Invariant($"  {Line(result.ObserverId)} | {result.Status} | Eye ({eye.X:G12}, {eye.Y:G12}, {eye.Z:G12}) | Depth {result.FovDepth:G9} | Spacing {result.RaySpacing:G9} rad | Refined rays {result.RefinementRayCount}"));
            if (result.Rays.Count == 0) continue;
            var nearest = result.Rays.MinBy(r => r.Distance)!;
            var endpoint = nearest.EndPoint;
            b.AppendLine(Invariant($"    Shortest ray index: {result.Rays.IndexOf(nearest)} | Endpoint ({endpoint.X:G12}, {endpoint.Y:G12}, {endpoint.Z:G12})"));
            b.AppendLine(Invariant($"    Distance min/max: {nearest.Distance:G12} / {result.Rays.Max(r => r.Distance):G12} | Hits: {result.HitCount}/{result.RayCount}"));
            foreach (var group in result.Rays.Where(r => r.Hit).GroupBy(r => r.ObstacleId))
                b.AppendLine(Invariant($"    Obstacle {Line(group.Key ?? "unknown")} | Hits {group.Count()} | Closest {group.Min(r => r.Distance):G12}"));
            b.AppendLine("    Inspect Results > Invalid Points and Invalid Rays to locate the failed sample.");
        }
        return b.ToString();
    }
}
