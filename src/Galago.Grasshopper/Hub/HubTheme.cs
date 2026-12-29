using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Galago.Grasshopper.Hub;

internal static class HubTheme
{
    internal static readonly Color Background = ColorTranslator.FromHtml("#EAF0F0");
    internal static readonly Color Surface = ColorTranslator.FromHtml("#F7FAFA");
    internal static readonly Color AccentWeak = ColorTranslator.FromHtml("#F4E4B9");
    internal static readonly Color AccentDark = ColorTranslator.FromHtml("#12346F");
    internal static readonly Color Ink = ColorTranslator.FromHtml("#101828");
    internal static readonly Color Muted = ColorTranslator.FromHtml("#667085");
    internal static readonly Color Border = ColorTranslator.FromHtml("#BFD0D0");

    internal static ToolStripRenderer CreateMenuRenderer() => new HubMenuRenderer();

    internal static void DrawRefresh(Graphics graphics, PointF center, Color ink, float rotation, float scale)
    {
        var state = graphics.Save();
        try
        {
            graphics.TranslateTransform(center.X, center.Y);
            graphics.RotateTransform(rotation);
            graphics.ScaleTransform(scale, scale);
            using var pen = new Pen(ink, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawArc(pen, -5, -5, 10, 10, 55, 305);
            graphics.DrawLines(pen, [new PointF(2.5f, -2), new PointF(5, 0), new PointF(7.5f, -2)]);
        }
        finally { graphics.Restore(state); }
    }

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

    private sealed class HubMenuRenderer() : ToolStripProfessionalRenderer(new HubMenuColors())
    {
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var state = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Box(e.Graphics, new RectangleF(2, 1, e.Item.Width - 4, e.Item.Height - 2),
                    AccentWeak, Border, 4);
            }
            finally { e.Graphics.Restore(state); }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? AccentDark : Muted;
            base.OnRenderItemText(e);
        }
    }

    private sealed class HubMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Surface;
        public override Color ImageMarginGradientBegin => Surface;
        public override Color ImageMarginGradientMiddle => Surface;
        public override Color ImageMarginGradientEnd => Surface;
        public override Color MenuBorder => Border;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Surface;
    }
}
