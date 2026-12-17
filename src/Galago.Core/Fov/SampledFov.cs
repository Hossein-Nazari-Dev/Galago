using Rhino.Geometry;

namespace Galago.Core.Fov;

public sealed class SampledFov
{
    internal SampledFov(IFov fov, List<Vector3d> directions, double spacing, SpatialSampleLayout? layout = null)
    {
        Fov = fov;
        RaySpacing = spacing;
        Directions = directions.AsReadOnly();
        SpatialLayout = layout;
    }

    public double RaySpacing { get; }
    public IFov Fov { get; }
    internal SpatialSampleLayout? SpatialLayout { get; }
    public IReadOnlyList<Vector3d> Directions { get; }
    public override string ToString() => $"Sampled FOV ({Directions.Count} directions)";
}
