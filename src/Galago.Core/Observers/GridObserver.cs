using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public sealed class GridObserver : ICellObserverSource
{
    private static int _counter;

    public GridObserver(Curve boundary, double spacing, double eyeHeight = 0.0, SampledFov? sampledFov = null, string? gridId = null)
    {
        Boundary = boundary ?? throw new ArgumentNullException(nameof(boundary));
        if (!Boundary.IsClosed)
            throw new ArgumentException("Boundary must be closed.", nameof(boundary));
        if (!double.IsFinite(spacing) || spacing <= 0)
            throw new ArgumentException("Spacing must be finite and greater than zero.", nameof(spacing));
        if (!double.IsFinite(eyeHeight))
            throw new ArgumentException("Eye height must be finite.", nameof(eyeHeight));
        if (!Boundary.TryGetPlane(out var plane, 0.001))
            throw new ArgumentException("Boundary must be planar.", nameof(boundary));

        GridId = string.IsNullOrWhiteSpace(gridId) ? $"grid_{_counter++:000}" : gridId;
        Spacing = spacing;
        EyeHeight = eyeHeight;
        SampledFov = sampledFov;
        Plane = plane;
        Generate();
    }

    public string GridId { get; }
    public Curve Boundary { get; }
    public Plane Plane { get; }
    public double Spacing { get; }
    public double ActualSpacingX { get; private set; }
    public double ActualSpacingY { get; private set; }
    public double EyeHeight { get; }
    public SampledFov? SampledFov { get; }
    public List<PointObserver> Observers { get; } = [];
    public List<GridCell> Cells { get; } = [];
    IReadOnlyList<PointObserver> ICellObserverSource.Observers => Observers;
    IReadOnlyList<GridCell> ICellObserverSource.Cells => Cells;

    public Mesh CreateMesh(IReadOnlySet<string>? excluded = null) => ObserverCellMesh.Create(Cells, excluded);

    internal static (int Columns, int Rows) CellCounts(double width, double height, double spacing)
    {
        var columns = Math.Max(1, Math.Floor(width / spacing));
        var rows = Math.Max(1, Math.Floor(height / spacing));
        var vertices = (columns + 1) * (rows + 1);
        if (!double.IsFinite(vertices) || vertices > Array.MaxLength)
            throw new ArgumentException("Grid exceeds the supported number of points. Increase Spacing.");
        return ((int)columns, (int)rows);
    }

    private void Generate()
    {
        var bbox = Boundary.GetBoundingBox(Plane);
        var xLength = bbox.Max.X - bbox.Min.X;
        var yLength = bbox.Max.Y - bbox.Min.Y;
        var (xCellCount, yCellCount) = CellCounts(xLength, yLength, Spacing);
        ActualSpacingX = xLength / xCellCount;
        ActualSpacingY = yLength / yCellCount;

        var cellIndex = 0;
        for (var column = 0; column < xCellCount; column++)
        {
            for (var row = 0; row < yCellCount; row++)
            {
                var center = Plane.PointAt(bbox.Min.X + (column + 0.5) * ActualSpacingX, bbox.Min.Y + (row + 0.5) * ActualSpacingY);
                if (!Contains(center))
                    continue;

                var observer = new PointObserver(center, EyeHeight, SampledFov, $"{GridId}_{cellIndex:000}", GridId)
                {
                    GridIndex = cellIndex,
                    GridRow = row,
                    GridColumn = column
                };
                Observers.Add(observer);

                Point3d Corner(int x, int y) =>
                    Plane.PointAt(bbox.Min.X + x * ActualSpacingX, bbox.Min.Y + y * ActualSpacingY);

                Cells.Add(new GridCell
                {
                    CellIndex = cellIndex++,
                    Row = row,
                    Column = column,
                    Center = center,
                    CornerPoints = [Corner(column, row), Corner(column + 1, row), Corner(column + 1, row + 1), Corner(column, row + 1)],
                    ObserverId = observer.ObserverId,
                    EyeOffsetZ = EyeHeight
                });
            }
        }
    }

    private bool Contains(Point3d point)
    {
        var containment = Boundary.Contains(point, Plane, 0.001);
        return containment is PointContainment.Inside or PointContainment.Coincident;
    }

    public override string ToString() => $"GridObserver(id={GridId}, observers={Observers.Count}, cells={Cells.Count})";
}
