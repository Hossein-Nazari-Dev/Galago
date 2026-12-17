using Rhino.Geometry;

namespace Galago.Core.Fov;

public sealed class SpatialPov : IFov
{
    private readonly Vector3d forward;
    private readonly Vector3d right;
    private readonly Vector3d up;

    public SpatialPov(double horizontalAngle, double verticalAngle, double range,
        Vector3d direction, Vector3d upDirection)
        : this(new AngularLimits(horizontalAngle / 2, horizontalAngle / 2,
            verticalAngle / 2, verticalAngle / 2), range, direction, upDirection)
    {
    }

    public SpatialPov(AngularLimits limits, double range, Vector3d direction, Vector3d upDirection)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (!double.IsFinite(range) || range <= 0)
            throw new ArgumentException("Range must be finite and greater than zero.");
        if (!direction.Unitize() || !upDirection.Unitize())
            throw new ArgumentException("Direction and Up Direction must be valid nonzero vectors.");

        var localRight = Vector3d.CrossProduct(direction, upDirection);
        if (localRight.Length <= 1e-9 || !localRight.Unitize())
            throw new ArgumentException("Direction and Up Direction must define a viewing plane.");

        forward = direction;
        right = localRight;
        up = Vector3d.CrossProduct(right, forward);
        Limits = limits;
        Depth = range;
    }

    public FovKind Kind => FovKind.ThreeDimensional;
    public Vector3d Direction => forward;
    public Vector3d UpDirection => up;
    public AngularLimits Limits { get; }
    public double Depth { get; }

    public Vector3d DirectionAt(double azimuth, double elevation)
    {
        var horizontal = forward * Math.Cos(azimuth) + right * Math.Sin(azimuth);
        return horizontal * Math.Cos(elevation) + up * Math.Sin(elevation);
    }
}
