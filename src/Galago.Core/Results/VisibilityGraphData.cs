using System.Numerics;

namespace Galago.Core.Results;

public sealed class VisibilityGraphData
{
    private const long UnreachableDepth = -1;
    private readonly int[][] adjacency;
    private readonly bool hasSymmetricAdjacency;
    private readonly object metricGate = new();
    private long[]? depthTotals;
    private double?[]? clusteringValues;
    private double[]? reciprocalDegrees;

    public VisibilityGraphData(bool directed, double? viewDepth, int[][] adjacency)
        : this(directed, viewDepth, adjacency, takeOwnership: false)
    { }

    private VisibilityGraphData(bool directed, double? viewDepth, int[][] adjacency, bool takeOwnership)
    {
        Directed = directed;
        ViewDepth = viewDepth;
        this.adjacency = takeOwnership ? adjacency : adjacency.Select(row => (int[])row.Clone()).ToArray();
        hasSymmetricAdjacency = takeOwnership && !directed;
        EdgeCount = this.adjacency.Sum(row => (long)row.Length) / (directed ? 1 : 2);
    }

    // Both the solver and the dataset reader build fresh adjacency rows.
    internal static VisibilityGraphData FromOwnedAdjacency(bool directed, double? viewDepth, int[][] adjacency) =>
        new(directed, viewDepth, adjacency, takeOwnership: true);

    public static IReadOnlyList<string> MetricNames { get; } = Array.AsReadOnly(new[]
    {
        "connectivity", "visual_integration", "mean_depth", "clustering_coefficient", "visual_control"
    });

    public bool Directed { get; }
    public double? ViewDepth { get; }
    public long EdgeCount { get; }

    public IEnumerable<(int Source, int Target)> Edges()
    {
        for (var source = 0; source < adjacency.Length; source++)
            foreach (var target in adjacency[source])
                if (Directed || source < target) yield return (source, target);
    }

    public double?[] Measure(string metric) => Measure(metric, null);

    internal double?[] Measure(string metric, int[]? sources)
    {
        var values = new double?[sources?.Length ?? adjacency.Length];
        if (values.Length == 0) return values;
        switch (metric)
        {
            case "clustering_coefficient":
                MeasureClustering(values, sources);
                break;
            case "mean_depth":
            case "visual_integration":
                MeasureDepth(values, sources, metric == "visual_integration");
                break;
            case "connectivity":
                for (var i = 0; i < values.Length; i++)
                    values[i] = adjacency[sources?[i] ?? i].Length;
                break;
            case "visual_control":
                var weights = GetReciprocalDegrees();
                for (var i = 0; i < values.Length; i++)
                {
                    var sum = 0.0;
                    foreach (var target in adjacency[sources?[i] ?? i])
                        sum += weights[target];
                    values[i] = sum;
                }
                break;
            default:
                throw new ArgumentException($"Unknown graph metric '{metric}'.");
        }
        return values;
    }

    private double[] GetReciprocalDegrees()
    {
        lock (metricGate)
        {
            if (reciprocalDegrees is not null) return reciprocalDegrees;
            var weights = new double[adjacency.Length];
            if (Directed)
            {
                var incoming = new int[adjacency.Length];
                foreach (var row in adjacency)
                    foreach (var target in row) incoming[target]++;
                for (var i = 0; i < weights.Length; i++) weights[i] = 1.0 / incoming[i];
            }
            else
                for (var i = 0; i < weights.Length; i++) weights[i] = 1.0 / adjacency[i].Length;
            return reciprocalDegrees = weights;
        }
    }

    private void MeasureDepth(double?[] values, int[]? sources, bool integration)
    {
        var targetCount = adjacency.Length - 1;
        if (targetCount < 1) return;
        lock (metricGate)
        {
            // Zero means unmeasured. Both metrics use the same integer sum of shortest-path hops.
            var totals = depthTotals ??= new long[adjacency.Length];
            var missing = 0;
            for (var i = 0; i < values.Length; i++)
                if (totals[sources?[i] ?? i] == 0) missing++;
            if (missing > 0)
            {
                var wordCount = MaskWordCount;
                var masks = CreateDenseMasks(wordCount, missing);
                var queue = new int[adjacency.Length];
                int[] visited = masks is null ? new int[adjacency.Length] : [];
                ulong[] visitedMask = masks is not null ? new ulong[wordCount] : [];
                for (var i = 0; i < values.Length; i++)
                {
                    var source = sources?[i] ?? i;
                    if (totals[source] != 0) continue;
                    var total = SumDepth(source, queue, visited, visitedMask, masks);
                    if (hasSymmetricAdjacency && total == UnreachableDepth)
                    {
                        Array.Fill(totals, UnreachableDepth);
                        return;
                    }
                    totals[source] = total;
                }
            }

            for (var i = 0; i < values.Length; i++)
            {
                var total = totals[sources?[i] ?? i];
                if (total != UnreachableDepth)
                    values[i] = integration ? targetCount / (double)total : total / (double)targetCount;
            }
        }
    }

    private long SumDepth(int source, int[] queue, int[] visited, ulong[] visitedMask, ulong[]? masks)
    {
        var head = 0;
        var tail = 1;
        var level = 0;
        long total = 0;
        var stamp = source + 1;
        queue[0] = source;
        if (masks is null) visited[source] = stamp;
        else
        {
            Array.Clear(visitedMask);
            visitedMask[source >> 6] = 1UL << (source & 63);
        }

        while (head < tail)
        {
            var end = tail;
            level++;
            while (head < end)
            {
                var current = queue[head++];
                if (masks is null)
                {
                    foreach (var target in adjacency[current])
                    {
                        if (visited[target] == stamp) continue;
                        visited[target] = stamp;
                        queue[tail++] = target;
                    }
                }
                else
                {
                    var offset = current * visitedMask.Length;
                    for (var word = 0; word < visitedMask.Length; word++)
                    {
                        var discovered = masks[offset + word] & ~visitedMask[word];
                        visitedMask[word] |= discovered;
                        while (discovered != 0)
                        {
                            queue[tail++] = (word << 6) + BitOperations.TrailingZeroCount(discovered);
                            discovered &= discovered - 1;
                        }
                    }
                }
                if (tail == adjacency.Length) return total + (long)(tail - end) * level;
            }
            total += (long)(tail - end) * level;
        }
        return UnreachableDepth;
    }

    private void MeasureClustering(double?[] values, int[]? sources)
    {
        lock (metricGate)
        {
            var cached = clusteringValues ??= new double?[adjacency.Length];
            var missing = 0;
            for (var i = 0; i < values.Length; i++)
                if (!cached[sources?[i] ?? i].HasValue) missing++;
            var wordCount = MaskWordCount;
            var masks = CreateDenseMasks(wordCount, missing);
            int[]? membership = null;
            for (var index = 0; index < values.Length; index++)
            {
                var source = sources?[index] ?? index;
                if (cached[source] is not double value)
                {
                    var neighbors = adjacency[source];
                    var degree = neighbors.Length;
                    var links = degree < 2 ? 0 : masks is not null && degree >= wordCount
                        ? CountDenseLinks(masks, wordCount, source, neighbors)
                        : CountSparseLinks(membership ??= new int[adjacency.Length], source + 1, neighbors);
                    value = degree < 2 ? 0 : links / ((double)degree * (degree - 1));
                    cached[source] = value;
                }

                values[index] = value;
            }
        }
    }

    private int MaskWordCount => (int)(((long)adjacency.Length + 63) / 64);

    private ulong[]? CreateDenseMasks(int wordCount, int measuredCount)
    {
        // Bound optional working memory. Sparse graphs and small selections use the same exact count with marked neighbors.
        const long maxMaskBytes = 32 * 1024 * 1024;
        var length = (long)adjacency.Length * wordCount;
        if (measuredCount < Math.Max(16, 2 * wordCount) || length * sizeof(ulong) > maxMaskBytes ||
            adjacency.Sum(row => (long)row.Length) < 8 * length)
            return null;

        var masks = new ulong[(int)length];
        for (var source = 0; source < adjacency.Length; source++)
            foreach (var target in adjacency[source])
                masks[source * wordCount + (target >> 6)] |= 1UL << (target & 63);
        return masks;
    }

    private static long CountDenseLinks(ulong[] masks, int wordCount, int source, int[] neighbors)
    {
        long links = 0;
        var sourceOffset = source * wordCount;
        foreach (var neighbor in neighbors)
        {
            var neighborOffset = neighbor * wordCount;
            for (var word = 0; word < wordCount; word++)
                links += BitOperations.PopCount(masks[sourceOffset + word] & masks[neighborOffset + word]);
        }
        return links;
    }

    private long CountSparseLinks(int[] membership, int stamp, int[] neighbors)
    {
        foreach (var neighbor in neighbors) membership[neighbor] = stamp;
        long links = 0;
        foreach (var neighbor in neighbors)
        {
            var row = adjacency[neighbor];
            if (row.Length <= 8L * neighbors.Length)
            {
                foreach (var target in row)
                    if (membership[target] == stamp) links++;
            }
            else
            {
                // Avoid scanning a high-degree neighbor when the measured neighborhood is small.
                foreach (var target in neighbors)
                    if (Array.BinarySearch(row, target) >= 0) links++;
            }
        }
        return links;
    }
}
