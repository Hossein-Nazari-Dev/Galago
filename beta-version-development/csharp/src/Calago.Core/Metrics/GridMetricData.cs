using Calago.Core.Results;
using Rhino.Geometry;

namespace Calago.Core.Metrics;

public sealed class GridMetricData
{
    public GridMetricData(IsovistResultSet resultSet, string metricName = "area", Vector3d? referenceDirection = null)
    {
        MetricName = string.IsNullOrWhiteSpace(metricName) ? "area" : metricName;
        ExcludedObserverIds = resultSet.ExcludedObserverIds.ToHashSet(StringComparer.Ordinal);
        Rows = resultSet.Results.Select(result => new GridMetricRow(result, new IsovistMetrics(result, referenceDirection), MetricName)).ToList();
    }

    public string MetricName { get; }
    public IReadOnlySet<string> ExcludedObserverIds { get; }
    public List<GridMetricRow> Rows { get; }
    public IReadOnlyList<string> ObserverIds => Rows.Select(row => row.ObserverId).ToList();
    public IReadOnlyList<Point3d> Points => Rows.Select(row => row.Position).ToList();
    public IReadOnlyList<double?> Values => Rows.Select(row => row.NumericValue).ToList();
    public IReadOnlyList<string> MissingObserverIds => Rows.Where(row => row.NumericValue is null).Select(row => row.ObserverId).ToList();
    public IReadOnlyDictionary<string, double> ValueByObserverId => Rows
        .Where(row => row.NumericValue.HasValue)
        .ToDictionary(row => row.ObserverId, row => row.NumericValue!.Value);
    public IReadOnlyList<int> BuildingHitCounts => Rows.Select(row => row.Metrics.BuildingHitCount).ToList();
    public IReadOnlyList<int> TreeHitCounts => Rows.Select(row => row.Metrics.TreeHitCount).ToList();

    public override string ToString() => $"GridMetricData(metric={MetricName}, count={Rows.Count})";
}

public sealed class GridMetricRow
{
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
    public IsovistMetrics Metrics { get; }
    public string MetricName { get; }
    public string ObserverId => Result.ObserverId;
    public Point3d Position => Result.Position;
    public Point3d Eye => Result.Eye;
    public double? NumericValue { get; }
}
