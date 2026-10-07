using Calago.Core.Metrics;
using Calago.Core.Observers;
using Rhino.Display;
using Rhino.Geometry;

namespace Calago.Core.Display;

public sealed class HeatmapBuilder
{
    public HeatmapBuilder(GridObserver grid, GridMetricData values, double? minValue = null, double? maxValue = null)
    {
        Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Values = values ?? throw new ArgumentNullException(nameof(values));
        MinValue = minValue;
        MaxValue = maxValue;
    }

    public GridObserver Grid { get; }
    public GridMetricData Values { get; }
    public double? MinValue { get; }
    public double? MaxValue { get; }

    public HeatmapData Build()
    {
        var validValues = Values.ValueByObserverId.Values.Where(double.IsFinite).ToList();
        if (validValues.Count == 0)
            throw new InvalidOperationException("Heatmap has no valid values.");

        var min = MinValue ?? validValues.Min();
        var max = MaxValue ?? validValues.Max();
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max)
            throw new ArgumentException("Heatmap domain must be finite with min <= max.");
        if (Math.Abs(max - min) <= 1e-12)
            max = min + 1.0;

        var mesh = new Mesh();
        var cellIndices = new List<int>();
        var blockedCellIndices = new List<int>();
        var cellValues = new List<double>();
        var cellColors = new List<Color4f>();

        foreach (var cell in Grid.Cells)
        {
            if (cell.Blocked)
            {
                blockedCellIndices.Add(cell.CellIndex);
                continue;
            }

            var values = cell.CornerObserverIds
                .Where(id => id is not null)
                .Select(id => Values.ValueByObserverId.TryGetValue(id!, out var value) ? value : (double?)null)
                .Where(value => value is not null && double.IsFinite(value.Value))
                .Select(value => value!.Value)
                .ToList();

            if (values.Count == 0)
                values.Add(NearestValue(cell.Center));

            var cellValue = values.Average();
            var color = ColorRamp((cellValue - min) / (max - min));
            var indices = cell.CornerPoints.Select(point =>
            {
                var index = mesh.Vertices.Add(point);
                mesh.VertexColors.Add(color.AsSystemColor());
                return index;
            }).ToArray();

            mesh.Faces.AddFace(indices[0], indices[1], indices[2], indices[3]);
            cellIndices.Add(cell.CellIndex);
            cellValues.Add(cellValue);
            cellColors.Add(color);
        }

        mesh.Normals.ComputeNormals();
        mesh.Compact();
        return new HeatmapData
        {
            Mesh = mesh,
            CellIndices = cellIndices,
            BlockedCellIndices = blockedCellIndices,
            CellValues = cellValues,
            CellColors = cellColors
        };
    }

    private double NearestValue(Point3d point)
    {
        double? bestDistance = null;
        double? bestValue = null;
        foreach (var observer in Grid.Observers)
        {
            if (!Values.ValueByObserverId.TryGetValue(observer.ObserverId, out var value))
                continue;
            var distance = observer.Position.DistanceTo(point);
            if (bestDistance is not null && distance >= bestDistance)
                continue;
            bestDistance = distance;
            bestValue = value;
        }
        return bestValue ?? throw new InvalidOperationException("Heatmap mesh cell has no observer values.");
    }

    private static Color4f ColorRamp(double value)
    {
        var t = Math.Clamp(value, 0.0, 1.0);
        double r;
        double g;
        double b;
        if (t < 0.5)
        {
            var local = t / 0.5;
            r = Lerp(40, 255, local);
            g = Lerp(90, 230, local);
            b = Lerp(200, 80, local);
        }
        else
        {
            var local = (t - 0.5) / 0.5;
            r = Lerp(255, 210, local);
            g = Lerp(230, 60, local);
            b = Lerp(80, 50, local);
        }
        return new Color4f((float)(r / 255.0), (float)(g / 255.0), (float)(b / 255.0), 0.86f);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
}
