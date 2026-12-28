using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Galago.Grasshopper.Hub;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;

namespace Galago.Grasshopper.Components;

public sealed class GalagoHubComponent()
    : GH_Component("Galago HUB", "HUB", "Open the Galago project page or browse sample Grasshopper definitions.", "Galago", "Utilities")
{
    public override Guid ComponentGuid => new("20BA6184-53D0-4A4F-9F6E-0F560FD7C54E");
    protected override Bitmap? Icon => IconLoader.Load();
    protected override void RegisterInputParams(GH_InputParamManager pManager) { }
    protected override void RegisterOutputParams(GH_OutputParamManager pManager) { }
    protected override void SolveInstance(IGH_DataAccess access) { }
    public override void CreateAttributes() => m_attributes = new HubAttributes(this);

    private sealed class HubAttributes(GalagoHubComponent owner) : GH_ComponentAttributes(owner)
    {
        private RectangleF projectButton;
        private RectangleF samplesButton;
        private RectangleF hovered;
        private RectangleF pressed;

        protected override void Layout()
        {
            Bounds = new RectangleF(Pivot.X - 108, Pivot.Y - 23, 216, 118);
            m_innerBounds = Bounds;
            projectButton = new RectangleF(Bounds.X + 12, Bounds.Y + 44, Bounds.Width - 24, 28);
            samplesButton = new RectangleF(projectButton.X, projectButton.Bottom + 6, projectButton.Width, projectButton.Height);
        }

        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
                return;

            var state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            HubTheme.Box(graphics, Bounds, HubTheme.Surface, Selected ? HubTheme.AccentDark : HubTheme.Border, 10, Selected ? 2 : 1);

            var fontFamily = SystemFonts.MessageBoxFont?.FontFamily ?? FontFamily.GenericSansSerif;
            using var title = new Font(fontFamily, 15, FontStyle.Bold, GraphicsUnit.Pixel);
            using var label = new Font(fontFamily, 12, FontStyle.Regular, GraphicsUnit.Pixel);
            using var ink = new SolidBrush(HubTheme.AccentDark);
            using var format = new StringFormat { LineAlignment = StringAlignment.Center };

            using var icon = IconLoader.Load();
            if (icon is not null)
                graphics.DrawImage(icon, new RectangleF(Bounds.X + 13, Bounds.Y + 10, 26, 26));

            graphics.DrawString("Galago HUB", title, ink, new RectangleF(Bounds.X + 47, Bounds.Y + 10, 156, 26), format);
            DrawLink(projectButton, "Project Page");
            DrawLink(samplesButton, "Sample Files");

            graphics.Restore(state);

            void DrawLink(RectangleF button, string text)
            {
                var active = !Owner.Locked && (hovered == button || pressed == button);
                HubTheme.Box(graphics, button, active ? HubTheme.AccentWeak : HubTheme.Background,
                    active ? HubTheme.AccentDark : HubTheme.Border, 6);
                var color = Owner.Locked ? HubTheme.Muted : HubTheme.AccentDark;
                using var buttonInk = new SolidBrush(color);
                using var arrow = new Pen(color, 1.2f);
                graphics.DrawString(text, label, buttonInk,
                    new RectangleF(button.X + 10, button.Y, button.Width - 32, button.Height), format);
                var right = button.Right - 11;
                var top = button.Y + 10;
                graphics.DrawLine(arrow, right - 7, top + 7, right, top);
                graphics.DrawLines(arrow, [new PointF(right - 5, top), new PointF(right, top), new PointF(right, top + 5)]);
            }
        }

        private RectangleF LinkAt(PointF point) =>
            projectButton.Contains(point) ? projectButton : samplesButton.Contains(point) ? samplesButton : RectangleF.Empty;

        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            var overButton = LinkAt(e.CanvasLocation);
            if (overButton != hovered)
            {
                hovered = overButton;
                sender.Invalidate();
            }
            return base.RespondToMouseMove(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (Owner.Locked || e.Button != MouseButtons.Left)
                return base.RespondToMouseDown(sender, e);
            pressed = LinkAt(e.CanvasLocation);
            if (pressed.IsEmpty)
                return base.RespondToMouseDown(sender, e);
            sender.Invalidate();
            return GH_ObjectResponse.Capture;
        }

        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (pressed.IsEmpty || e.Button != MouseButtons.Left)
                return base.RespondToMouseUp(sender, e);
            var button = pressed;
            pressed = RectangleF.Empty;
            sender.Invalidate();
            if (!Owner.Locked && button == LinkAt(e.CanvasLocation))
            {
                Action open = button == projectButton ? HubActions.OpenProjectPage : HubActions.OpenSampleFiles;
                sender.BeginInvoke(open);
            }
            return GH_ObjectResponse.Release;
        }

        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e) =>
            GH_ObjectResponse.Handled;
    }
}
