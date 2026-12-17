using Rhino.Geometry;

namespace Galago.Core.Fov;

public sealed class ConePov : IFov
{
    private readonly Vector3d radialX;
    private readonly Vector3d radialY;

    public ConePov(double halfAngle, double depth, Vector3d direction)
    {
        if (!double.IsFinite(halfAngle) || halfAngle < 0 || halfAngle > Math.PI)
            throw new ArgumentOutOfRangeException(nameof(halfAngle), "Half Angle must be between zero and half a turn.");
        if (!double.IsFinite(depth) || depth <= 0)
            throw new ArgumentException("Depth must be finite and greater than zero.", nameof(depth));
        if (!direction.Unitize())
            throw new ArgumentException("Direction must be a valid nonzero vector.", nameof(direction));

        HalfAngle = halfAngle;
        Depth = depth;
        Direction = direction;

        var reference = Math.Abs(direction.Z) < 0.9 ? Vector3d.ZAxis : Vector3d.YAxis;
        var tangent = Vector3d.CrossProduct(reference, direction);
        tangent.Unitize();
        radialX = tangent;
        radialY = Vector3d.CrossProduct(direction, radialX);
    }

    public FovKind Kind => HalfAngle == 0 ? FovKind.OneDimensional : FovKind.ThreeDimensional;
    public double HalfAngle { get; }
    public double Depth { get; }
    public Vector3d Direction { get; }

    public Vector3d DirectionAt(double offset, double rotation)
    {
        if (offset == 0)
            return Direction;
        if (offset == Math.PI)
            return -Direction;

        var radial = radialX * Math.Cos(rotation) + radialY * Math.Sin(rotation);
        return Direction * Math.Cos(offset) + radial * Math.Sin(offset);
    }
}
