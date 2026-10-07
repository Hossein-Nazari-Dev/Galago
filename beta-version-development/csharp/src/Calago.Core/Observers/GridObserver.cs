using Calago.Core.Fov;
using Rhino.Geometry;

namespace Calago.Core.Observers;

public sealed class GridObserver
{
    private static int _counter;

    public GridObserver(Curve boundary, double spacing, double eyeHeight = 0.0, IFov? fov = null, string? gridId = null)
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
        Fov = fov;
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
    public IFov? Fov { get; }
    public List<PointObserver> Observers { get; } = [];
    public List<GridCell> Cells { get; } = [];

    public Mesh Mesh
    {
        get
        {
            var mesh = new Mesh();
            var indexByPoint = new Dictionary<(double X, double Y, double Z), int>();
            foreach (var cell in Cells)
            {
                var face = new int[4];
                for (var i = 0; i < 4; i++)
                {
                    var p = cell.CornerPoints[i];
                    var key = (Math.Round(p.X, 9), Math.Round(p.Y, 9), Math.Round(p.Z, 9));
                    if (!indexByPoint.TryGetValue(key, out var vertexIndex))
                    {
                        vertexIndex = mesh.Vertices.Add(p);
                        indexByPoint[key] = vertexIndex;
                    }
                    face[i] = vertexIndex;
                }
                mesh.Faces.AddFace(face[0], face[1], face[2], face[3]);
            }
            mesh.Normals.ComputeNormals();
            mesh.Compact();
            return mesh;
        }
    }

    private void Generate()
    {
        var bbox = Boundary.GetBoundingBox(Plane);
        var xLength = bbox.Max.X - bbox.Min.X;
        var yLength = bbox.Max.Y - bbox.Min.Y;
        var xCellCount = Math.Max(1, (int)Math.Floor(xLength / Spacing));
        var yCellCount = Math.Max(1, (int)Math.Floor(yLength / Spacing));
        ActualSpacingX = xLength / xCellCount;
        ActualSpacingY = yLength / yCellCount;

        var pointByCell = new Dictionary<(int Column, int Row), Point3d>();
        var observerByCell = new Dictionary<(int Column, int Row), PointObserver>();
        var index = 0;

        for (var column = 0; column <= xCellCount; column++)
        {
            for (var row = 0; row <= yCellCount; row++)
            {
                var point = Plane.PointAt(bbox.Min.X + column * ActualSpacingX, bbox.Min.Y + row * ActualSpacingY);
                pointByCell[(column, row)] = point;
                if (!Contains(point))
                    continue;

                var observer = new PointObserver(point, EyeHeight, Fov, $"{GridId}_{index:000}", GridId)
                {
                    GridIndex = index,
                    GridRow = row,
                    GridColumn = column
                };
                Observers.Add(observer);
                observerByCell[(column, row)] = observer;
                index++;
            }
        }

        var cellIndex = 0;
        for (var column = 0; column < xCellCount; column++)
        {
            for (var row = 0; row < yCellCount; row++)
            {
                var center = Plane.PointAt(bbox.Min.X + (column + 0.5) * ActualSpacingX, bbox.Min.Y + (row + 0.5) * ActualSpacingY);
                if (!Contains(center))
                    continue;

                var keys = new[] { (column, row), (column + 1, row), (column + 1, row + 1), (column, row + 1) };
                Cells.Add(new GridCell
                {
                    CellIndex = cellIndex++,
                    Row = row,
                    Column = column,
                    Center = center,
                    CornerPoints = keys.Select(key => pointByCell[key]).ToArray(),
                    CornerObserverIds = keys.Select(key => observerByCell.TryGetValue(key, out var observer) ? observer.ObserverId : null).ToArray()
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
