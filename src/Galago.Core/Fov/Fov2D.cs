using Rhino.Geometry;

namespace Galago.Core.Fov;

public sealed class Fov2D : IFov
{
    public Fov2D(double angle, double depth, Vector3d direction)
    {
        if (!double.IsFinite(angle) || angle <= 0 || angle > Math.Tau)
            throw new ArgumentException("Angle must be greater than zero and at most one full turn.");
        if (!double.IsFinite(depth) || depth <= 0)
            throw new ArgumentException("View Depth must be finite and greater than zero.");

        if (!direction.IsValid || (direction.X == 0 && direction.Y == 0))
            throw new ArgumentException("View Direction must have a nonzero horizontal projection.");

        Angle = angle;
        Depth = depth;
        Heading = Math.Atan2(direction.Y, direction.X);
    }

    public FovKind Kind => FovKind.TwoDimensional;
    public double Angle { get; }
    public double Depth { get; }
    public double Heading { get; }
    public bool IsOmnidirectional => Angle == Math.Tau;
    public bool IsDirectional => !IsOmnidirectional;

    public Vector3d DirectionAt(double fraction)
    {
        var angle = Heading + Angle * (IsOmnidirectional ? fraction : fraction - 0.5);
        return new Vector3d(Math.Cos(angle), Math.Sin(angle), 0);
    }
}
