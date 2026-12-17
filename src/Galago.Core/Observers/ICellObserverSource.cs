using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public interface ICellObserverSource
{
    string GridId { get; }
    SampledFov? SampledFov { get; }
    IReadOnlyList<PointObserver> Observers { get; }
    IReadOnlyList<GridCell> Cells { get; }
}

internal static class ObserverCellMesh
{
    internal static Mesh Create(IEnumerable<GridCell> cells, IReadOnlySet<string>? excluded)
    {
        var mesh = new Mesh();
        var vertices = new Dictionary<(double X, double Y, double Z), int>();
        foreach (var cell in cells)
        {
            if (excluded?.Contains(cell.ObserverId) == true) continue;
            var face = new int[cell.CornerPoints.Length];
            for (var i = 0; i < face.Length; i++)
            {
                var p = cell.CornerAtEye(i);
                var key = (Math.Round(p.X, 9), Math.Round(p.Y, 9), Math.Round(p.Z, 9));
                if (!vertices.TryGetValue(key, out var index))
                {
                    index = mesh.Vertices.Add(p);
                    vertices.Add(key, index);
                }
                face[i] = index;
            }
            if (face.Length == 3) mesh.Faces.AddFace(face[0], face[1], face[2]);
            else mesh.Faces.AddFace(face[0], face[1], face[2], face[3]);
        }
        mesh.Normals.ComputeNormals();
        mesh.Compact();
        return mesh;
    }
}
