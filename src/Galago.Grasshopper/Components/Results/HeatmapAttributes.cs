using System.Drawing;
using System.Drawing.Drawing2D;
using Galago.Core.Display;
using Galago.Grasshopper.Hub;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Attributes;

namespace Galago.Grasshopper.Components;

internal sealed class HeatmapAttributes(HeatmapComponent owner) : GH_ComponentAttributes(owner)
{
    private RectangleF panel;

    protected override void Layout()
    {
        var box = LayoutComponentBox(Owner);
        var height = Math.Max(56, box.Height);
        m_innerBounds = new RectangleF(box.X + (box.Width - 156) / 2,
            box.Y + (box.Height - height) / 2, 156, height);
        LayoutInputParams(Owner, m_innerBounds);
        LayoutOutputParams(Owner, m_innerBounds);
        Bounds = LayoutBounds(Owner, m_innerBounds);
        panel = new RectangleF(m_innerBounds.Left + 5, m_innerBounds.Top + (height - 46) / 2, 146, 46);
    }

    protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
    {
        if (channel != GH_CanvasChannel.Objects)
        {
            base.Render(canvas, g, channel);
            return;
        }

        RenderComponentCapsule(canvas, g, true, false, true, true, true, false);
        var state = g.Save();
        try
        {
            g.TranslateTransform(panel.Left, panel.Top);
            DrawPanel(g);
        }
        finally { g.Restore(state); }
    }

    private void DrawPanel(Graphics g)
    {
        using var font = new Font("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel);
        using var bold = new Font("Segoe UI", 11, FontStyle.Bold, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(HubTheme.Ink);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };
        HubTheme.Box(g, new RectangleF(0, 0, 146, 46), HubTheme.Surface, HubTheme.Border, 4);
        var map = owner.PreviewMap;
        if (owner.Locked || owner.MultipleMaps || map?.ColorMinimum is not double low ||
            map.ColorMaximum is not double high)
        {
            var label = owner.Locked ? "Disabled" : owner.MultipleMaps ? "Multiple ranges" : "Heatmap";
            g.DrawString(label, bold, ink, new RectangleF(0, 0, 146, 46), center);
            return;
        }
        g.DrawString(IsovistMetricsComponent.Label(map.MetricName), bold, ink, new RectangleF(0, 0, 146, 17), center);
        var bar = new Rectangle(7, 19, 132, 9);
        if (map.LegendColors.Count == 1)
        {
            using var brush = new SolidBrush(map.LegendColors[0]);
            g.FillRectangle(brush, bar);
            g.DrawString(HeatmapStyle.FormatLabel(low, map.RoundPrecision), font, ink, new RectangleF(0, 29, 146, 15), center);
            return;
        }
        var colors = (map.PaletteColors.Count > 1 ? map.PaletteColors : map.LegendColors).ToArray();
        using var gradient = new LinearGradientBrush(bar, colors[0], colors[^1], 0f);
        gradient.InterpolationColors = new ColorBlend(colors.Length)
        {
            Colors = colors,
            Positions = Enumerable.Range(0, colors.Length).Select(i => i / (float)(colors.Length - 1)).ToArray()
        };
        g.FillRectangle(gradient, bar);
        g.DrawString(HeatmapStyle.FormatLabel(low, map.RoundPrecision), font, ink, 5, 29);
        center.Alignment = StringAlignment.Far;
        g.DrawString(HeatmapStyle.FormatLabel(high, map.RoundPrecision), font, ink, new RectangleF(72, 29, 69, 15), center);
    }
}
