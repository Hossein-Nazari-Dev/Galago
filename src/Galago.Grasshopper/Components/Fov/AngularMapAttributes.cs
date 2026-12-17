using System.Drawing;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Attributes;

namespace Galago.Grasshopper.Components;

internal sealed class AngularMapAttributes(AngularMapComponent owner) : GH_ComponentAttributes(owner)
{
    private RectangleF map;

    protected override void Layout()
    {
        const float mapWidth = 128;
        const float mapHeight = mapWidth / 2;
        const float padding = 8;
        var nativeBox = LayoutComponentBox(Owner);
        var width = mapWidth + 2 * padding;
        var height = Math.Max(nativeBox.Height, mapHeight + 2 * padding);
        m_innerBounds = new RectangleF(
            nativeBox.X + (nativeBox.Width - width) / 2,
            nativeBox.Y + (nativeBox.Height - height) / 2,
            width, height);

        LayoutInputParams(Owner, m_innerBounds);
        LayoutOutputParams(Owner, m_innerBounds);
        Bounds = LayoutBounds(Owner, m_innerBounds);
        map = new RectangleF(m_innerBounds.Left + padding,
            m_innerBounds.Top + (height - mapHeight) / 2, mapWidth, mapHeight);
    }

    protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
    {
        if (channel != GH_CanvasChannel.Objects)
        {
            base.Render(canvas, graphics, channel);
            return;
        }

        RenderComponentCapsule(canvas, graphics, drawComponentBaseBox: true,
            drawComponentNameBox: false, drawJaggedEdges: true, drawParameterGrips: true,
            drawParameterNames: true, drawZuiElements: false);

        using var outside = new SolidBrush(Color.FromArgb(59, 70, 85));
        using var active = new SolidBrush(Color.FromArgb(134, 200, 190));
        using var border = new Pen(Selected ? Color.Teal : Color.FromArgb(95, 106, 122));
        using var grid = new Pen(Color.FromArgb(125, 235, 244, 246));
        using var activeBorder = new Pen(Color.FromArgb(14, 91, 83));

        graphics.FillRectangle(outside, map);
        if (owner.PreviewLimits is { } limits && !owner.Locked)
        {
            var left = map.Left + (float)((limits.MinAzimuth + Math.PI) / Math.Tau) * map.Width;
            var top = map.Top + (float)((Math.PI / 2 - limits.MaxElevation) / Math.PI) * map.Height;
            var width = (float)(limits.HorizontalSpan / Math.Tau) * map.Width;
            var height = (float)(limits.VerticalSpan / Math.PI) * map.Height;
            graphics.FillRectangle(active, left, top, width, height);
            graphics.DrawRectangle(activeBorder, left, top, width, height);
        }

        var centerX = map.Left + map.Width / 2;
        var centerY = map.Top + map.Height / 2;
        graphics.DrawLine(grid, centerX, map.Top, centerX, map.Bottom);
        graphics.DrawLine(grid, map.Left, centerY, map.Right, centerY);
        graphics.DrawRectangle(border, map.X, map.Y, map.Width, map.Height);
    }
}
