using Rhino.Geometry;

namespace Calago.Core.Fov;

public sealed class Fov1D : IFov
{
    public Fov1D(Vector3d direction, double depth = 10.0)
    {
        if (!double.IsFinite(depth) || depth <= 0)
            throw new ArgumentException("Depth must be finite and greater than zero.", nameof(depth));

        if (!direction.Unitize())
            throw new ArgumentException("Direction is invalid.", nameof(direction));

        Depth = depth;
        Directions = new[] { direction };
    }

    public FovKind Kind => FovKind.OneDimensional;
    public double Depth { get; }
    public IReadOnlyList<Vector3d> Directions { get; }
}
