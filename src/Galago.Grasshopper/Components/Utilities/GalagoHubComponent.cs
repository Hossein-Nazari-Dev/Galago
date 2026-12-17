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
    : GH_Component("Galago HUB", "HUB", "Open the Galago project page.", "Galago", "Utilities")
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
        private bool hovered;

        protected override void Layout()
        {
            Bounds = new RectangleF(Pivot.X - 112, Pivot.Y - 26, 224, 104);
            m_innerBounds = Bounds;
            projectButton = new RectangleF(Bounds.X + 12, Bounds.Y + 62, Bounds.Width - 24, 30);
        }

        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
                return;

            var state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            HubTheme.Box(graphics, Bounds, HubTheme.Background, Selected ? HubTheme.AccentDark : HubTheme.Border, 10, Selected ? 2 : 1);

            using var title = HubTheme.Font(13, true);
            using var label = HubTheme.Font(11);
            using var ink = new SolidBrush(HubTheme.Ink);
            using var format = new StringFormat { LineAlignment = StringAlignment.Center };

            using var icon = IconLoader.Load();
            if (icon is not null)
                graphics.DrawImage(icon, new RectangleF(Bounds.X + 14, Bounds.Y + 19, 24, 24));

            graphics.DrawString("Galago HUB", title, ink, new RectangleF(Bounds.X + 47, Bounds.Y + 19, 170, 24), format);

            using var divider = new Pen(HubTheme.Border);
            graphics.DrawLine(divider, Bounds.X + 12, Bounds.Y + 53, Bounds.Right - 12, Bounds.Y + 53);

            var active = hovered && !Owner.Locked;
            HubTheme.Box(graphics, projectButton, active ? HubTheme.AccentWeak : HubTheme.Surface,
                active ? HubTheme.AccentDark : HubTheme.Border, 6);
            using var buttonInk = new SolidBrush(Owner.Locked ? HubTheme.Muted : HubTheme.Ink);
            var textBounds = new RectangleF(projectButton.X + 12, projectButton.Y,
                projectButton.Width - 24, projectButton.Height);
            graphics.DrawString("Project Page", label, buttonInk, textBounds, format);

            graphics.Restore(state);
        }

        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            var overButton = projectButton.Contains(e.CanvasLocation);
            if (overButton != hovered)
            {
                hovered = overButton;
                sender.Invalidate();
            }
            return base.RespondToMouseMove(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (!Owner.Locked && e.Button == MouseButtons.Left && projectButton.Contains(e.CanvasLocation))
            {
                sender.BeginInvoke(new Action(HubActions.OpenProjectPage));
                return GH_ObjectResponse.Handled;
            }
            return base.RespondToMouseDown(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e) =>
            GH_ObjectResponse.Handled;
    }
}
