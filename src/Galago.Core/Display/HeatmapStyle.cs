using System.Drawing;
using System.Globalization;
using Rhino.Geometry;

namespace Galago.Core.Display;

public sealed class HeatmapStyle
{
    public HeatmapStyle(double? minimum = null, double? maximum = null,
        IEnumerable<Color>? colors = null, bool reverse = false)
        : this(minimum, maximum, colors, reverse, 11, null, null)
    {
    }

    public HeatmapStyle(double? minimum, double? maximum, IEnumerable<Color>? colors, bool reverse,
        int legendSteps, Plane? legendPlane, double? legendSwatchSize)
        : this(minimum, maximum, colors, reverse, legendSteps, legendPlane, legendSwatchSize, null, 4)
    {
    }

    public HeatmapStyle(double? minimum, double? maximum, IEnumerable<Color>? colors, bool reverse,
        int legendSteps, Plane? legendPlane, double? legendSwatchSize, double? step, int roundPrecision)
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
        if (legendSteps is < 2 or > 32)
            throw new ArgumentException("Legend Steps must be between 2 and 32.");
        if (legendPlane is { IsValid: false })
            throw new ArgumentException("Legend Plane must be valid.");
        if (legendSwatchSize is double size && (!double.IsFinite(size) || size <= 0))
            throw new ArgumentException("Legend Size must be finite and greater than zero.");
        LegendSteps = legendSteps;
        LegendPlane = legendPlane;
        LegendSwatchSize = legendSwatchSize;
        if (step is double spacing && (!double.IsFinite(spacing) || spacing <= 0))
            throw new ArgumentException("Step must be finite and greater than zero.");
        if (roundPrecision is < 0 or > 15)
            throw new ArgumentException("Round Precision must be between 0 and 15.");
        Step = step;
        RoundPrecision = roundPrecision;
    }

    public double? Minimum { get; }
    public double? Maximum { get; }
    public IReadOnlyList<Color> Colors { get; }
    public int LegendSteps { get; }
    public Plane? LegendPlane { get; }
    public double? LegendSwatchSize { get; }
    public double? Step { get; }
    public int RoundPrecision { get; }

    public (double Minimum, double Maximum)? ResolveDomain(IReadOnlyList<double> values)
    {
        if (values.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("Color scale values must be finite.", nameof(values));
        if (values.Count == 0 && (!Minimum.HasValue || !Maximum.HasValue))
            return null;
        var min = Minimum ?? Math.Min(values.Min(), Maximum ?? double.PositiveInfinity);
        var max = Maximum ?? Math.Max(values.Max(), Minimum ?? double.NegativeInfinity);
        return (min, max);
    }

    public IReadOnlyList<double> GetLegendValues(double minimum, double maximum)
    {
        if (minimum == maximum) return [minimum];
        if (Step is not double step)
            return Enumerable.Range(0, LegendSteps).Select(i =>
            {
                var weight = i / (double)(LegendSteps - 1);
                return minimum * (1 - weight) + maximum * weight;
            }).ToArray();

        // The viewport represents each swatch as a quad with four distinct vertices.
        var maxLabels = Array.MaxLength / 4;
        if ((maximum * 0.5 - minimum * 0.5) / step >= maxLabels * 0.5)
            throw new ArgumentException("Step exceeds the mesh capacity for this range. Increase Step.");
        var values = new List<double> { minimum };
        for (var i = 1; i < maxLabels; i++)
        {
            var value = Math.FusedMultiplyAdd(i, step, minimum);
            if (value >= maximum || Math.BitIncrement(value) >= maximum)
            {
                values.Add(maximum);
                return values;
            }
            if (value <= values[^1])
                throw new ArgumentException("Step is too small to distinguish values in this range.");
            values.Add(value);
        }
        throw new ArgumentException("Step exceeds the mesh capacity for this range. Increase Step.");
    }

    public static string FormatLabel(double value, int precision)
    {
        var rounded = Math.Round(value, precision);
        return rounded == 0 ? "0" : rounded.ToString("0." + new string('#', precision), CultureInfo.InvariantCulture);
    }

    public Color ColorAt(double value, double minimum, double maximum)
    {
        if (!double.IsFinite(value) || !double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum > maximum)
            throw new ArgumentException("Value and color limits must be finite, with minimum <= maximum.");
        // A constant dataset uses the middle color; do not invent a larger numeric domain.
        var t = minimum == maximum ? (value < minimum ? 0 : value > maximum ? 1
            : Maximum.HasValue && !Minimum.HasValue ? 1 : Minimum.HasValue && !Maximum.HasValue ? 0 : 0.5)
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
