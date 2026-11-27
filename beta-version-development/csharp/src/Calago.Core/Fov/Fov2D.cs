using Rhino.Geometry;

namespace Calago.Core.Fov;

public sealed class Fov2D : IFov
{
    public Fov2D(double angle = 360.0, double resolution = 5.0, double depth = 10.0, Vector3d? direction = null)
    {
        if (!double.IsFinite(angle) || angle <= 0)
            throw new ArgumentException("Angle must be finite and greater than zero.", nameof(angle));
        if (!double.IsFinite(resolution) || resolution <= 0)
            throw new ArgumentException("Resolution must be finite and greater than zero.", nameof(resolution));
        if (!double.IsFinite(depth) || depth <= 0)
            throw new ArgumentException("Depth must be finite and greater than zero.", nameof(depth));

        Angle = Math.Min(angle, 360.0);
        RequestedResolution = resolution;
        Depth = depth;
        Direction = direction ?? Vector3d.XAxis;
        if (!Direction.Unitize())
            Direction = Vector3d.XAxis;
        Directions = BuildDirections();
    }

    public FovKind Kind => FovKind.TwoDimensional;
    public double Angle { get; }
    public double RequestedResolution { get; }
    public double ActualResolution { get; private set; }
    public double Depth { get; }
    public Vector3d Direction { get; }
    public bool IsOmnidirectional => Math.Abs(Angle - 360.0) <= 1e-9;
    public bool IsDirectional => !IsOmnidirectional;
    public IReadOnlyList<Vector3d> Directions { get; }

    private IReadOnlyList<Vector3d> BuildDirections()
    {
        var rayCount = Math.Max(3, (int)Math.Ceiling(Angle / RequestedResolution));
        ActualResolution = Angle / (IsOmnidirectional ? rayCount : rayCount - 1);
        var start = Math.Atan2(Direction.Y, Direction.X);
        if (IsDirectional)
            start -= ToRadians(Angle) * 0.5;

        var directions = new List<Vector3d>(rayCount);
        for (var i = 0; i < rayCount; i++)
        {
            var t = IsOmnidirectional ? i / (double)rayCount : i / Math.Max(1.0, rayCount - 1.0);
            var a = start + ToRadians(Angle) * t;
            directions.Add(new Vector3d(Math.Cos(a), Math.Sin(a), 0.0));
        }

        return directions;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
