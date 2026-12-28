using System.Drawing;
using Galago.Grasshopper.Hub;

namespace Galago.Grasshopper.Components;

internal static class GraphActivityPlot
{
    private static readonly PointF[] Nodes = [
        new(-25, 4), new(-13, -16), new(-9, 19), new(6, -24),
        new(7, -2), new(25, -12), new(23, 18)
    ];
    // Each wave visits the nodes in order. These links form a schematic, independent of the solved graph.
    private static readonly int[] Parents = [0, 0, 1, 1, 4, 2];
    private static readonly (int From, int To)[] CrossLinks = [(2, 4), (3, 5), (4, 6)];

    internal static void Draw(Graphics graphics, TimeSpan? checkingElapsed)
    {
        const double hopMilliseconds = 640;
        var cycleMilliseconds = hopMilliseconds * (Parents.Length + 1);
        var position = checkingElapsed is { } elapsed
            ? elapsed.TotalMilliseconds % cycleMilliseconds / hopMilliseconds
            : -1;
        var reached = Math.Min((int)Math.Floor(position), Parents.Length);

        using var wire = new Pen(Color.FromArgb(110, HubTheme.Border), 0.9f);
        using var traced = new Pen(Color.FromArgb(200, HubTheme.AccentWeak), 1.15f);
        using var pulse = new SolidBrush(HubTheme.Surface);
        using var lit = new SolidBrush(HubTheme.AccentWeak);
        using var dormant = new SolidBrush(HubTheme.Border);
        foreach (var (from, to) in CrossLinks)
            graphics.DrawLine(wire, Nodes[from], Nodes[to]);
        for (var hop = 0; hop < Parents.Length; hop++)
            graphics.DrawLine(hop < reached ? traced : wire, Nodes[Parents[hop]], Nodes[hop + 1]);

        if (reached >= 0 && reached < Parents.Length)
        {
            var start = Nodes[Parents[reached]];
            var end = Nodes[reached + 1];
            var fraction = (float)(position - reached);
            var head = new PointF(start.X + (end.X - start.X) * fraction, start.Y + (end.Y - start.Y) * fraction);
            graphics.DrawLine(traced, start, head);
            Dot(pulse, head, 2.4f);
        }

        for (var index = 0; index < Nodes.Length; index++)
        {
            var energized = index <= reached;
            Dot(energized ? lit : dormant, Nodes[index], energized ? 2.9f : 1.8f);
        }

        void Dot(Brush brush, PointF center, float radius) =>
            graphics.FillEllipse(brush, center.X - radius, center.Y - radius, radius * 2, radius * 2);
    }
}
