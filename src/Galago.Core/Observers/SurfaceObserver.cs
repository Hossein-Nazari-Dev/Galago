using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public sealed class SurfaceObserver : ICellObserverSource
{
    private static int nextId;

    public SurfaceObserver(Brep surface, double spacing, double eyeHeight, SampledFov sampledFov, string? id = null)
        : this(CreateSampleMesh(surface, spacing), eyeHeight, sampledFov, id) { }

    public SurfaceObserver(Mesh mesh, double eyeHeight, SampledFov sampledFov, string? id = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(sampledFov);
        if (!mesh.IsValid || mesh.Faces.Count == 0 || !double.IsFinite(eyeHeight))
            throw new ArgumentException("Supply a valid mesh with faces and a finite eye offset.");

        Mesh = mesh;
        EyeHeight = eyeHeight;
        SampledFov = sampledFov;
        GridId = string.IsNullOrWhiteSpace(id) ? $"surface_{Interlocked.Increment(ref nextId):000}" : id.Trim();
        var observers = new List<PointObserver>(mesh.Faces.Count);
        var cells = new List<GridCell>(mesh.Faces.Count);
        for (var index = 0; index < mesh.Faces.Count; index++)
        {
            var face = mesh.Faces[index];
            var center = mesh.Faces.GetFaceCenter(index);
            var observer = new PointObserver(center, eyeHeight, sampledFov, $"{GridId}_{index:000}", GridId)
                { GridIndex = index, GridRow = 0, GridColumn = index };
            observers.Add(observer);
            Point3d At(int vertex) => mesh.Vertices.Point3dAt(vertex);
            cells.Add(new GridCell
            {
                CellIndex = index, Row = 0, Column = index, Center = center, ObserverId = observer.ObserverId,
                EyeOffsetZ = eyeHeight, CornerPoints = face.IsTriangle ? [At(face.A), At(face.B), At(face.C)]
                    : [At(face.A), At(face.B), At(face.C), At(face.D)]
            });
        }
        Observers = observers.AsReadOnly();
        Cells = cells.AsReadOnly();
    }

    public Mesh Mesh { get; }
    public double EyeHeight { get; }
    public string GridId { get; }
    public SampledFov SampledFov { get; }
    public IReadOnlyList<PointObserver> Observers { get; }
    public IReadOnlyList<GridCell> Cells { get; }

    private static Mesh CreateSampleMesh(Brep surface, double spacing)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (!surface.IsValid || !double.IsFinite(spacing) || spacing <= 0)
            throw new ArgumentException("Supply valid surface geometry and a positive finite Grid Spacing.");

        using var area = AreaMassProperties.Compute(surface);
        var diagonal = surface.GetBoundingBox(true).Diagonal.Length;
        if (area is null || !double.IsFinite(area.Area) || area.Area <= 0)
            throw new ArgumentException("The surface must have positive finite area.");
        if (diagonal / spacing > 100_000 || area.Area / spacing / spacing > 100_000)
            throw new ArgumentException("The requested surface grid is too dense. Increase Grid Spacing.");

        using var parameters = new MeshingParameters
        {
            SimplePlanes = false,
            RefineGrid = true,
            MinimumEdgeLength = spacing * 0.1,
            MaximumEdgeLength = spacing
        };
        var patches = Mesh.CreateFromBrep(surface, parameters);
        if (patches is null || patches.Length == 0)
            throw new ArgumentException("Could not mesh the surface. Check the Brep and Grid Spacing.");

        try
        {
            if (patches.Sum(mesh => (long)mesh.Faces.Count) > 100_000)
                throw new ArgumentException("The generated surface grid is too dense. Increase Grid Spacing.");
            var combined = new Mesh();
            foreach (var patch in patches) combined.Append(patch);
            return combined;
        }
        finally
        {
            foreach (var patch in patches) patch.Dispose();
        }
    }
}
