using System.Drawing;

namespace Calago.Core.Display;

/// <summary>Built-in evenly spaced color stops, ordered from low to high values.</summary>
public static class HeatmapPalettes
{
    public const string DefaultName = "Blue - Yellow - Red";

    private static readonly IReadOnlyDictionary<string, int[]> Stops = new Dictionary<string, int[]>
    {
        [DefaultName] = [0x285AC8, 0xFFE650, 0xD23C32],
        ["Blues"] = [0xEFF6FF, 0xB9D8F2, 0x72AAD4, 0x3478B0, 0x123B65],
        ["Greens"] = [0xF0F8EC, 0xC5E3B5, 0x88C279, 0x43934B, 0x18562D],
        ["Heat"] = [0x1A102A, 0x772448, 0xD3443B, 0xF79540, 0xFFF2AC],
        ["Blue - White - Red"] = [0x2453A0, 0x8EB6DB, 0xF7F7F7, 0xDE958C, 0xAA302C],
        ["Grayscale"] = [0x202020, 0xF5F5F5]
    };

    public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(Stops.Keys.ToArray());

    public static IReadOnlyList<Color> GetColors(string name)
    {
        if (!Stops.TryGetValue(name, out var stops))
            throw new ArgumentException($"Unknown palette: {name}. Choose a preset from the Heatmap Style menu.", nameof(name));
        return Array.AsReadOnly(stops.Select(rgb => Color.FromArgb(219,
            (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255)).ToArray());
    }
}
