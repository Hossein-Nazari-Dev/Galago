namespace Galago.Core.Fov;

public sealed class AngularLimits
{
    public AngularLimits(double left, double right, double down, double up)
    {
        ValidateLimit(left, Math.PI, nameof(left));
        ValidateLimit(right, Math.PI, nameof(right));
        ValidateLimit(down, Math.PI / 2, nameof(down));
        ValidateLimit(up, Math.PI / 2, nameof(up));
        if (left + right == 0 || down + up == 0)
            throw new ArgumentException("The active region needs a positive horizontal and vertical span.");

        MinAzimuth = -left;
        MaxAzimuth = right;
        MinElevation = -down;
        MaxElevation = up;
    }

    public double MinAzimuth { get; }
    public double MaxAzimuth { get; }
    public double MinElevation { get; }
    public double MaxElevation { get; }
    public double HorizontalSpan => MaxAzimuth - MinAzimuth;
    public double VerticalSpan => MaxElevation - MinElevation;
    public bool CoversFullAzimuth => MinAzimuth == -Math.PI && MaxAzimuth == Math.PI;

    private static void ValidateLimit(double value, double maximum, string name)
    {
        if (!double.IsFinite(value) || value < 0 || value > maximum)
            throw new ArgumentOutOfRangeException(name, $"The {name} limit must be between zero and {maximum:G4} radians.");
    }

    public override string ToString() => $"Angular Limits ({HorizontalSpan:G3} × {VerticalSpan:G3} rad)";
}
