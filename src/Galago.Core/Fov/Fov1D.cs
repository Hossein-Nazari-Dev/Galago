using Rhino.Geometry;

namespace Galago.Core.Fov;

public sealed class Fov1D : IFov
{
    public Fov1D(Vector3d direction, double depth = 10.0)
    {
        if (!double.IsFinite(depth) || depth <= 0)
            throw new ArgumentException("Depth must be finite and greater than zero.", nameof(depth));

        if (!direction.Unitize())
            throw new ArgumentException("Direction is invalid.", nameof(direction));

        Depth = depth;
        Direction = direction;
    }

    public FovKind Kind => FovKind.OneDimensional;
    public double Depth { get; }
    public Vector3d Direction { get; }
}
