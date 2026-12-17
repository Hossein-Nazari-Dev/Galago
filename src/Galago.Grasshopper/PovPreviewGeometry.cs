using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Grasshopper;

internal static class PovPreviewGeometry
{
    public static IEnumerable<Curve> Create(IFov pov, Point3d origin)
    {
        if (pov is SpatialPov spatial)
        {
            foreach (var curve in SpatialWireframe(spatial, origin))
                yield return curve;
            yield break;
        }

        if (pov is Fov1D ray)
        {
            yield return new LineCurve(origin, origin + ray.Direction * ray.Depth);
            yield break;
        }

        if (pov is ConePov cone)
        {
            if (cone.HalfAngle == 0)
                yield return new LineCurve(origin, origin + cone.Direction * cone.Depth);
            else
                foreach (var curve in ConeWireframe(cone, origin))
                    yield return curve;
            yield break;
        }

        if (pov is Fov2D horizontal)
        {
            const int segments = 48;
            var count = horizontal.IsOmnidirectional ? segments : segments + 1;
            var points = Enumerable.Range(0, count)
                .Select(i => origin + horizontal.DirectionAt(i / (double)segments) * horizontal.Depth).ToList();
            if (horizontal.IsDirectional)
                points.Insert(0, origin);

            points.Add(points[0]);
            yield return new PolylineCurve(points);
        }
    }

    public static IEnumerable<Line> SampledRays(SampledFov sampled, Point3d origin) =>
        sampled.Directions.Select(direction => new Line(origin, origin + direction * sampled.Fov.Depth));

    private static IEnumerable<Curve> ConeWireframe(ConePov pov, Point3d origin)
    {
        const int subdivisions = 48;
        const int meridians = 4;
        bool fullSphere = pov.HalfAngle == Math.PI;
        Point3d At(double offset, double rotation) => origin + pov.DirectionAt(offset, rotation) * pov.Depth;

        var rings = fullSphere ? 3 : 4;
        for (var ring = 1; ring <= rings; ring++)
        {
            var offset = pov.HalfAngle * ring / 4;
            var points = Enumerable.Range(0, subdivisions)
                .Select(i => At(offset, Math.Tau * i / subdivisions)).ToList();
            points.Add(points[0]);
            yield return new PolylineCurve(points);
        }

        for (var segment = 0; segment < meridians; segment++)
        {
            var rotation = Math.Tau * segment / meridians;
            var points = Enumerable.Range(0, subdivisions + 1)
                .Select(i => At(pov.HalfAngle * i / subdivisions, rotation)).ToList();
            yield return new PolylineCurve(points);
            if (!fullSphere)
                yield return new LineCurve(origin, points[^1]);
        }
    }

    private static IEnumerable<Curve> SpatialWireframe(SpatialPov pov, Point3d origin)
    {
        const int subdivisions = 48;
        var mask = pov.Limits;
        Point3d At(double azimuth, double elevation) => origin + pov.DirectionAt(azimuth, elevation) * pov.Depth;

        const int divisions = 4;
        for (var row = 0; row <= divisions; row++)
        {
            var elevation = mask.MinElevation + mask.VerticalSpan * row / divisions;
            if (Math.Abs(elevation) >= Math.PI / 2)
                continue;

            yield return new PolylineCurve(Enumerable.Range(0, subdivisions + 1)
                .Select(i => At(mask.MinAzimuth + mask.HorizontalSpan * i / subdivisions, elevation)));
        }

        var columns = mask.CoversFullAzimuth ? divisions : divisions + 1;
        for (var column = 0; column < columns; column++)
        {
            var azimuth = mask.MinAzimuth + mask.HorizontalSpan * column / divisions;
            yield return new PolylineCurve(Enumerable.Range(0, subdivisions + 1)
                .Select(i => At(azimuth, mask.MinElevation + mask.VerticalSpan * i / subdivisions)));
        }

        if (!mask.CoversFullAzimuth)
        {
            foreach (var elevation in new[] { mask.MinElevation, mask.MaxElevation })
            {
                yield return new LineCurve(origin, At(mask.MinAzimuth, elevation));
                if (Math.Abs(elevation) < Math.PI / 2)
                    yield return new LineCurve(origin, At(mask.MaxAzimuth, elevation));
            }
        }
    }
}
