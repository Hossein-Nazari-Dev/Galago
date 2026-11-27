using System.Drawing;

namespace Calago.Core.Display;

/// <summary>Reusable color settings. Auto limits are resolved separately for each heatmap.</summary>
public sealed class HeatmapStyle
{
    public HeatmapStyle(double? minimum = null, double? maximum = null,
        IEnumerable<Color>? colors = null, bool reverse = false)
    {
        if ((minimum.HasValue && !double.IsFinite(minimum.Value)) ||
            (maximum.HasValue && !double.IsFinite(maximum.Value)) || minimum > maximum)
            throw new ArgumentException("Color limits must be finite with minimum <= maximum.");
        Minimum = minimum;
        Maximum = maximum;
        var palette = (colors ?? HeatmapPalettes.GetColors(HeatmapPalettes.DefaultName)).ToArray();
        if (palette.Length < 2 || palette.Any(color => color.IsEmpty))
            throw new ArgumentException("Provide at least two valid colors, ordered from low to high values.", nameof(colors));
        if (reverse) Array.Reverse(palette);
        Colors = Array.AsReadOnly(palette);
    }

    public double? Minimum { get; }
    public double? Maximum { get; }
    public IReadOnlyList<Color> Colors { get; }

    public (double Minimum, double Maximum)? ResolveDomain(IReadOnlyList<double> values)
    {
        if (values.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("Color scale values must be finite.", nameof(values));
        if (values.Count == 0 && (!Minimum.HasValue || !Maximum.HasValue))
            return null;
        var min = Minimum ?? values.Min();
        var max = Maximum ?? values.Max();
        if (min > max)
            throw new ArgumentException("Color minimum exceeds maximum. Set both limits or use the automatic domain.");
        return (min, max);
    }

    public Color ColorAt(double value, double minimum, double maximum)
    {
        if (!double.IsFinite(value) || !double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum > maximum)
            throw new ArgumentException("Value and color limits must be finite, with minimum <= maximum.");
        // A constant dataset uses the middle color; do not invent a larger numeric domain.
        var t = minimum == maximum ? (value < minimum ? 0 : value > maximum ? 1 : 0.5)
            : value <= minimum ? 0 : value >= maximum ? 1
            : double.IsFinite(maximum - minimum) ? (value - minimum) / (maximum - minimum)
            : (value * 0.5 - minimum * 0.5) / (maximum * 0.5 - minimum * 0.5);
        var position = Math.Clamp(t, 0, 1) * (Colors.Count - 1);
        var index = Math.Min((int)position, Colors.Count - 2);
        var fraction = position - index;
        var a = Colors[index];
        var b = Colors[index + 1];
        int Blend(byte low, byte high) => (int)Math.Round(low + (high - low) * fraction);
        return Color.FromArgb(Blend(a.A, b.A), Blend(a.R, b.R), Blend(a.G, b.G), Blend(a.B, b.B));
    }

    public override string ToString() => $"HeatmapStyle(colors={Colors.Count}, min={Minimum?.ToString("G6") ?? "auto"}, max={Maximum?.ToString("G6") ?? "auto"})";
}
