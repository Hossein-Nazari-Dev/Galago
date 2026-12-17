using Rhino.Geometry;

namespace Galago.Core.Fov;

public static class FovSampler
{
    // Bound a single direction buffer to roughly 24 MB before collection overhead.
    private const int MaxDirections = 1_000_000;

    public static SampledFov Sample(IFov fov, double spacing)
    {
        if (!double.IsFinite(spacing) || spacing <= 0)
            throw new ArgumentException("Ray Spacing must be finite and greater than zero.");

        return fov switch
        {
            Fov1D ray => new SampledFov(fov, [ray.Direction], spacing),
            Fov2D horizontal => new SampledFov(fov, SampleHorizontal(horizontal, spacing), spacing),
            ConePov cone => SampleCone(cone, spacing),
            SpatialPov spatial => SampleSpatial(spatial, spacing),
            _ => throw new ArgumentException("Unsupported field of view.")
        };
    }

    private static List<Vector3d> SampleHorizontal(Fov2D fov, double spacing)
    {
        var steps = Steps(fov.Angle, spacing, fov.IsOmnidirectional ? 3 : 2);
        var count = fov.IsOmnidirectional ? steps : steps + 1;
        CheckCount(count);
        var directions = new List<Vector3d>(count);
        for (var i = 0; i < count; i++)
            directions.Add(fov.DirectionAt(i / (double)steps));
        return directions;
    }

    private static SampledFov SampleCone(ConePov fov, double spacing)
    {
        var directions = new List<Vector3d> { fov.Direction };
        if (fov.HalfAngle == 0)
            return new SampledFov(fov, directions, spacing);

        var rings = Steps(fov.HalfAngle, spacing, 2);
        var around = Steps(Math.Tau, spacing, 4);
        CheckCount(1L + (long)rings * around);
        for (var ring = 1; ring <= rings; ring++)
        {
            var offset = ring == rings ? fov.HalfAngle : fov.HalfAngle * ring / rings;
            if (offset == Math.PI)
            {
                directions.Add(-fov.Direction);
                continue;
            }

            for (var i = 0; i < around; i++)
                directions.Add(fov.DirectionAt(offset, Math.Tau * i / around));
        }

        return new SampledFov(fov, directions, spacing,
            new SpatialSampleLayout(around, true, true, fov.HalfAngle == Math.PI, rings + 1));
    }

    private static SampledFov SampleSpatial(SpatialPov fov, double spacing)
    {
        var limits = fov.Limits;
        var horizontal = Steps(limits.HorizontalSpan, spacing, limits.CoversFullAzimuth ? 3 : 2);
        var vertical = Steps(limits.VerticalSpan, spacing, 2);
        var columns = limits.CoversFullAzimuth ? horizontal : horizontal + 1;
        CheckCount((long)columns * (vertical + 1));
        var directions = new List<Vector3d>();
        for (var row = 0; row <= vertical; row++)
        {
            var elevation = row == vertical ? limits.MaxElevation :
                limits.MinElevation + limits.VerticalSpan * row / vertical;
            if (Math.Abs(elevation) == Math.PI / 2)
            {
                directions.Add(fov.DirectionAt(0, elevation));
                continue;
            }

            for (var column = 0; column < columns; column++)
            {
                var azimuth = limits.MinAzimuth + limits.HorizontalSpan * column / horizontal;
                directions.Add(fov.DirectionAt(azimuth, elevation));
            }
        }

        return new SampledFov(fov, directions, spacing, new SpatialSampleLayout(columns, limits.CoversFullAzimuth,
            limits.MinElevation == -Math.PI / 2, limits.MaxElevation == Math.PI / 2, vertical + 1));
    }

    private static int Steps(double angle, double spacing, int minimum)
    {
        var steps = Math.Ceiling(angle / spacing);
        if (!double.IsFinite(steps) || steps > MaxDirections)
            ThrowTooManyDirections();
        return Math.Max(minimum, (int)steps);
    }

    private static void CheckCount(long count)
    {
        if (count > MaxDirections)
            ThrowTooManyDirections();
    }

    private static void ThrowTooManyDirections() =>
        throw new ArgumentException("Ray Spacing produces too many directions. Increase Ray Spacing.");
}
