using System.Drawing;
using System.Drawing.Drawing2D;

namespace Calago.Grasshopper.Hub;

internal static class HubTheme
{
    internal static readonly Color Background = ColorTranslator.FromHtml("#EAF0F0");
    internal static readonly Color Surface = ColorTranslator.FromHtml("#F7FAFA");
    internal static readonly Color Accent = ColorTranslator.FromHtml("#D3A946");
    internal static readonly Color AccentWeak = ColorTranslator.FromHtml("#F4E4B9");
    internal static readonly Color AccentDark = ColorTranslator.FromHtml("#12346F");
    internal static readonly Color Ink = ColorTranslator.FromHtml("#101828");
    internal static readonly Color Muted = ColorTranslator.FromHtml("#667085");
    internal static readonly Color Border = ColorTranslator.FromHtml("#BFD0D0");

    internal static Font Font(float size, bool bold = false, GraphicsUnit unit = GraphicsUnit.Pixel) =>
        new("Consolas", size, bold ? FontStyle.Bold : FontStyle.Regular, unit);

    internal static GraphicsPath Rounded(RectangleF box, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(box.Left, box.Top, d, d, 180, 90);
        path.AddArc(box.Right - d, box.Top, d, d, 270, 90);
        path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
        path.AddArc(box.Left, box.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static void Box(Graphics graphics, RectangleF bounds, Color fill, Color stroke, float radius, float width = 1)
    {
        using var path = Rounded(bounds, radius);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(stroke, width);
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
    }
}
