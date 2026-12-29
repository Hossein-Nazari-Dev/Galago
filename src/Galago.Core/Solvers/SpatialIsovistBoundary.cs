using Galago.Core.Fov;
using Galago.Core.Results;
using Rhino.Geometry;

namespace Galago.Core.Solvers;

internal static class SpatialIsovistBoundary
{
    internal static IEnumerable<int> BuildSteps(SampledFov sampled, IReadOnlyList<RayResult> rays, Point3d eye,
        Action<Mesh?, double?> complete, bool interactive)
    {
        if (sampled.SpatialLayout is not { } layout || rays.Count != sampled.Directions.Count)
        {
            complete(null, null);
            yield break;
        }

        var mesh = new Mesh();
        var delivered = false;
        try
        {
            mesh.Vertices.UseDoublePrecisionVertices = true;
            for (var index = 0; index < rays.Count; index++)
            {
                mesh.Vertices.Add(rays[index].EndPoint);
                if (interactive && index % 32 == 31) yield return index + 1;
            }
            if (layout.NeedsCap)
                mesh.Vertices.Add(eye);
            if (layout.SeparateCapVertices)
                mesh.Vertices.Add(eye);

            var faceCount = 0;
            var signedVolume = 0.0;
            foreach (var (a, b, c) in layout.Faces(rays.Count))
            {
                mesh.Faces.AddFace(a, b, c);
                if (a < rays.Count && b < rays.Count && c < rays.Count)
                {
                    var u = rays[a].EndPoint - eye;
                    var v = rays[b].EndPoint - eye;
                    var w = rays[c].EndPoint - eye;
                    signedVolume += u * Vector3d.CrossProduct(v, w) / 6;
                }
                if (interactive && ++faceCount % 32 == 0) yield return faceCount;
            }

            if (!mesh.IsValid || !mesh.IsClosed || !double.IsFinite(signedVolume) || signedVolume == 0)
            {
                complete(null, null);
                yield break;
            }

            mesh.Normals.ComputeNormals();
            complete(mesh, Math.Abs(signedVolume));
            delivered = true;
        }
        finally
        {
            if (!delivered) mesh.Dispose();
        }
    }
}
