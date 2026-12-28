using Galago.Core.Results;
using Rhino.Geometry;

namespace Galago.Core.Metrics;

public sealed class GridMetricData
{
    public GridMetricData(IsovistResultSet resultSet, string metricName = "area", Vector3d? referenceDirection = null)
        : this(resultSet, metricName, referenceDirection, null)
    { }

    public GridMetricData(IsovistResultSet resultSet, string metricName, Vector3d? referenceDirection, ResultFilter? filter)
    {
        MetricName = string.IsNullOrWhiteSpace(metricName) ? "area" : metricName;
        Grids = filter?.FiltersObservers == true
            ? resultSet.Grids.Select(grid => grid with { Cells = grid.Cells.Where(cell => filter.IncludesObserver(cell.ObserverId)).ToArray() })
                .Where(grid => grid.Cells.Count > 0).ToArray()
            : resultSet.Grids;
        ExcludedObserverIds = resultSet.ExcludedObserverIds.ToHashSet(StringComparer.Ordinal);
        bool Includes(IsovistResult result) => filter?.IncludesObserver(result.ObserverId) ?? true;
        if (resultSet.Graph is { } graph)
        {
            if (filter?.FiltersContacts == true) throw new ArgumentException("Visibility Graph results support Observer IDs only.");
            var sources = filter?.FiltersObservers == true
                ? Enumerable.Range(0, resultSet.Count).Where(index => Includes(resultSet.Results[index])).ToArray()
                : null;
            var values = graph.Measure(MetricName, sources);
            Rows = Enumerable.Range(0, sources?.Length ?? resultSet.Count)
                .Select(index => new GridMetricRow(resultSet.Results[sources?[index] ?? index], MetricName, values[index]))
                .ToList();
        }
        else
            Rows = resultSet.Results.Where(Includes)
                .Select(result => new GridMetricRow(result, new IsovistMetrics(result, referenceDirection, filter), MetricName)).ToList();
    }

    public string MetricName { get; }
    public IReadOnlyList<ResultGrid> Grids { get; }
    public IReadOnlySet<string> ExcludedObserverIds { get; }
    public List<GridMetricRow> Rows { get; }
    public IReadOnlyList<string> ObserverIds => Rows.Select(row => row.ObserverId).ToList();
    public IReadOnlyList<Point3d> Points => Rows.Select(row => row.Position).ToList();
    public IReadOnlyList<double?> Values => Rows.Select(row => row.NumericValue).ToList();
    public IReadOnlyList<string> MissingObserverIds => Rows.Where(row => row.NumericValue is null).Select(row => row.ObserverId).ToList();
    public IReadOnlyDictionary<string, double> ValueByObserverId => Rows
        .Where(row => row.NumericValue.HasValue)
        .ToDictionary(row => row.ObserverId, row => row.NumericValue!.Value);

    public override string ToString() => $"GridMetricData(metric={MetricName}, count={Rows.Count})";
}

public sealed class GridMetricRow
{
    internal GridMetricRow(IsovistResult result, string metricName, double? value)
    {
        Result = result;
        MetricName = metricName;
        NumericValue = value;
    }

    public GridMetricRow(IsovistResult result, IsovistMetrics metrics, string metricName)
    {
        Result = result;
        Metrics = metrics;
        MetricName = metricName;
        var value = metrics.Value(metricName);
        if (value is null)
            return;
        if (value is not IConvertible convertible)
            throw new ArgumentException($"Metric is not numeric for heatmap: {metricName}");
        var number = convertible.ToDouble(System.Globalization.CultureInfo.InvariantCulture);
        if (!double.IsFinite(number))
            return;
        NumericValue = number;
    }

    public IsovistResult Result { get; }
    public IsovistMetrics? Metrics { get; }
    public string MetricName { get; }
    public string ObserverId => Result.ObserverId;
    public Point3d Position => Result.Position;
    public Point3d Eye => Result.Eye;
    public double? NumericValue { get; }
}
