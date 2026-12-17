using Galago.Core.Fov;
using Galago.Core.Results;
using Rhino.Geometry;

namespace Galago.Core.Solvers;

internal static class SpatialIsovistBoundary
{
    internal static (Mesh? Mesh, double? Volume) Build(SampledFov sampled, IReadOnlyList<RayResult> rays, Point3d eye)
    {
        if (sampled.SpatialLayout is not { } layout || rays.Count != sampled.Directions.Count)
            return (null, null);

        var mesh = new Mesh();
        mesh.Vertices.UseDoublePrecisionVertices = true;
        foreach (var ray in rays)
            mesh.Vertices.Add(ray.EndPoint);
        if (layout.NeedsCap)
            mesh.Vertices.Add(eye);
        if (layout.SeparateCapVertices)
            mesh.Vertices.Add(eye);

        var signedVolume = 0.0;
        foreach (var (a, b, c) in layout.Faces(rays.Count))
        {
            mesh.Faces.AddFace(a, b, c);
            if (a >= rays.Count || b >= rays.Count || c >= rays.Count)
                continue;

            var u = rays[a].EndPoint - eye;
            var v = rays[b].EndPoint - eye;
            var w = rays[c].EndPoint - eye;
            signedVolume += u * Vector3d.CrossProduct(v, w) / 6;
        }

        if (!mesh.IsValid || !mesh.IsClosed || !double.IsFinite(signedVolume) || signedVolume == 0)
        {
            mesh.Dispose();
            return (null, null);
        }

        mesh.Normals.ComputeNormals();
        return (mesh, Math.Abs(signedVolume));
    }
}
