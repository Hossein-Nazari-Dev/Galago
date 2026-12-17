namespace Galago.Core.Results;

public sealed class VisibilityGraphData(bool directed, double? viewDepth, int[][] adjacency)
{
    public static IReadOnlyList<string> MetricNames { get; } = Array.AsReadOnly(new[]
    {
        "connectivity", "visual_integration", "mean_depth", "clustering_coefficient", "visual_control"
    });

    public bool Directed { get; } = directed;
    public double? ViewDepth { get; } = viewDepth;
    public long EdgeCount => adjacency.Sum(row => (long)row.Length) / (Directed ? 1 : 2);

    public IEnumerable<(int Source, int Target)> Edges()
    {
        for (var source = 0; source < adjacency.Length; source++)
            foreach (var target in adjacency[source])
                if (Directed || source < target) yield return (source, target);
    }

    public double?[] Measure(string metric)
    {
        var values = new double?[adjacency.Length];
        var depthMetric = metric is "mean_depth" or "visual_integration";
        var distances = depthMetric ? new int[adjacency.Length] : [];
        var queue = new Queue<int>();
        var incoming = new int[adjacency.Length];
        if (Directed && metric == "visual_control")
            foreach (var row in adjacency)
                foreach (var target in row) incoming[target]++;

        for (var i = 0; i < values.Length; i++)
        {
            var neighbors = adjacency[i];
            var degree = neighbors.Length;
            values[i] = metric switch
            {
                "connectivity" => degree,
                "visual_control" => neighbors.Sum(n => 1.0 / (Directed ? incoming[n] : adjacency[n].Length)),
                "clustering_coefficient" => degree < 2 ? 0 : Clustering(neighbors),
                "mean_depth" or "visual_integration" => Depth(i),
                _ => throw new ArgumentException($"Unknown graph metric '{metric}'.")
            };
        }
        return values;

        double Clustering(int[] neighbors)
        {
            long links = 0;
            foreach (var source in neighbors)
                foreach (var target in neighbors)
                    if (Array.BinarySearch(adjacency[source], target) >= 0) links++;
            return links / ((double)neighbors.Length * (neighbors.Length - 1));
        }

        double? Depth(int source)
        {
            if (adjacency.Length < 2) return null;
            Array.Fill(distances, -1);
            distances[source] = 0;
            queue.Clear();
            queue.Enqueue(source);
            var reached = 1;
            long total = 0;
            while (queue.Count > 0 && reached < adjacency.Length)
            {
                var next = queue.Dequeue();
                foreach (var neighbor in adjacency[next])
                {
                    if (distances[neighbor] >= 0) continue;
                    distances[neighbor] = distances[next] + 1;
                    total += distances[neighbor];
                    reached++;
                    queue.Enqueue(neighbor);
                }
            }
            if (reached != adjacency.Length) return null;
            return metric == "mean_depth" ? total / (double)(reached - 1) : (reached - 1) / (double)total;
        }
    }
}
