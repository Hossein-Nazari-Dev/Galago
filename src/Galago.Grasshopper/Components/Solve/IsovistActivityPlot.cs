using System.Drawing;
using Galago.Core.Fov;
using Galago.Grasshopper.Hub;

namespace Galago.Grasshopper.Components;

internal static class IsovistActivityPlot
{
    private const float Radius = 23;
    private const double SampleAngle = Math.Tau / 12;

    internal static void Draw(Graphics graphics, FovKind kind, TimeSpan elapsed)
    {
        using var wire = new Pen(Color.FromArgb(110, HubTheme.Border), 0.9f);
        using var traced = new Pen(HubTheme.AccentWeak, 1.15f);
        using var pulse = new SolidBrush(HubTheme.Surface);
        using var lit = new SolidBrush(HubTheme.AccentWeak);
        var phase = elapsed.TotalMilliseconds % 2400 / 2400;

        if (kind == FovKind.OneDimensional)
        {
            var start = new PointF(-24, 0);
            var end = new PointF(24, 0);
            var head = new PointF(start.X + (end.X - start.X) * (float)phase, 0);
            graphics.DrawLine(wire, start, end);
            graphics.DrawLine(traced, start, head);
            Dot(lit, start, 2.5f);
            Dot(lit, end, 2);
            Dot(pulse, head, 2.4f);
            return;
        }

        graphics.DrawEllipse(wire, -Radius, -Radius, Radius * 2, Radius * 2);
        if (kind == FovKind.TwoDimensional)
        {
            for (var index = 0; index < 12; index++)
                Dot(lit, OnRing(index * SampleAngle, Radius, Radius), 1.3f);

            var head = OnRing(phase * Math.Tau, Radius, Radius);
            var previous = OnRing(phase * Math.Tau - SampleAngle, Radius, Radius);
            graphics.DrawLine(wire, PointF.Empty, previous);
            graphics.DrawLine(traced, PointF.Empty, head);
            Dot(lit, PointF.Empty, 2.5f);
            Dot(pulse, head, 2.4f);
            return;
        }

        graphics.DrawEllipse(wire, -10, -Radius, 20, Radius * 2);
        var sample = (int)(phase * 36);
        for (var row = 0; row < 3; row++)
        {
            var width = row == 1 ? Radius : 19;
            var y = (row - 1) * 11;
            graphics.DrawEllipse(wire, -width, y - 5, width * 2, 10);
            for (var column = 0; column < 12; column++)
            {
                var point = OnRing(column * SampleAngle, width, 5, y);
                var active = row * 12 + column == sample;
                if (active) graphics.DrawLine(traced, PointF.Empty, point);
                Dot(active ? pulse : lit, point, active ? 2.4f : 1.25f);
            }
        }
        Dot(lit, PointF.Empty, 2);

        void Dot(Brush brush, PointF point, float radius) =>
            graphics.FillEllipse(brush, point.X - radius, point.Y - radius, radius * 2, radius * 2);
    }

    private static PointF OnRing(double angle, float xRadius, float yRadius, float y = 0) =>
        new(xRadius * (float)Math.Cos(angle), y + yRadius * (float)Math.Sin(angle));
}
