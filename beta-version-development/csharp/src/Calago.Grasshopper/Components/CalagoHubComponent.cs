using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Calago.Grasshopper.Hub;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;

namespace Calago.Grasshopper.Components;

public sealed class CalagoHubComponent()
    : GH_Component("CALAGO HUB", "HUB", "Open CALAGO community, learning, and update resources.", "CALAGO", "Help")
{
    public override Guid ComponentGuid => new("20BA6184-53D0-4A4F-9F6E-0F560FD7C54E");
    protected override Bitmap? Icon => IconLoader.Load();
    protected override void RegisterInputParams(GH_InputParamManager pManager) { }
    protected override void RegisterOutputParams(GH_OutputParamManager pManager) { }
    protected override void SolveInstance(IGH_DataAccess access) { }
    public override void CreateAttributes() => m_attributes = new HubAttributes(this);

    internal void RunAction(int index)
    {
        if (Locked)
            return;
        if (index == 0)
            HubActions.JoinCommunity();
        else if (index == 1)
            HubActions.Learn();
        else if (index == 2)
            HubActions.CheckUpdate();
    }

    private sealed class HubAttributes(CalagoHubComponent owner) : GH_ComponentAttributes(owner)
    {
        private readonly RectangleF[] _buttons = new RectangleF[3];
        private int _hovered = -1;

        protected override void Layout()
        {
            Bounds = new RectangleF(Pivot.X - 112, Pivot.Y - 26, 224, 180);
            m_innerBounds = Bounds;
            for (var i = 0; i < 3; i++)
                _buttons[i] = new RectangleF(Bounds.X + 12, Bounds.Y + 62 + 36 * i, Bounds.Width - 24, 30);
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
            using var kicker = HubTheme.Font(8, true);
            using var ink = new SolidBrush(HubTheme.Ink);
            using var muted = new SolidBrush(HubTheme.AccentDark);
            using var format = new StringFormat { LineAlignment = StringAlignment.Center };

            var icon = IconLoader.Load();
            if (icon is not null)
                graphics.DrawImage(icon, new RectangleF(Bounds.X + 14, Bounds.Y + 19, 24, 24));

            graphics.DrawString("CALAGO", kicker, muted, new RectangleF(Bounds.X + 47, Bounds.Y + 10, 160, 14), format);
            graphics.DrawString("CALAGO HUB", title, ink, new RectangleF(Bounds.X + 47, Bounds.Y + 25, 170, 23), format);

            using var divider = new Pen(HubTheme.Border);
            graphics.DrawLine(divider, Bounds.X + 12, Bounds.Y + 53, Bounds.Right - 12, Bounds.Y + 53);

            string[] labels = ["Join Community", "Learn CALAGO", "Check Update"];
            for (var i = 0; i < 3; i++)
            {
                var disabled = Owner.Locked;
                var over = _hovered == i && !disabled;
                HubTheme.Box(graphics, _buttons[i], over ? HubTheme.AccentWeak : HubTheme.Surface, over ? HubTheme.AccentDark : HubTheme.Border, 6);
                using var foreground = new SolidBrush(disabled ? HubTheme.Muted : HubTheme.Ink);
                graphics.DrawString(labels[i], label, foreground, new RectangleF(_buttons[i].X + 12, _buttons[i].Y, _buttons[i].Width - 38, _buttons[i].Height), format);

                var x = _buttons[i].Right - 17;
                var y = _buttons[i].Top + 15;
                using var mark = new Pen(disabled ? HubTheme.Muted : HubTheme.AccentDark, 1.2f);
                if (i == 0)
                {
                    graphics.DrawLine(mark, x - 4, y, x + 4, y);
                    graphics.DrawLine(mark, x, y - 4, x, y + 4);
                }
                else if (i == 1)
                {
                    graphics.DrawLine(mark, x - 4, y + 4, x + 4, y - 4);
                    graphics.DrawLine(mark, x - 2, y - 4, x + 4, y - 4);
                    graphics.DrawLine(mark, x + 4, y - 4, x + 4, y + 2);
                }
                else
                {
                    graphics.DrawArc(mark, x - 5, y - 5, 10, 10, 35, 285);
                    graphics.DrawLine(mark, x + 4, y - 4, x + 4, y);
                    graphics.DrawLine(mark, x + 4, y, x, y);
                }
            }

            graphics.Restore(state);
        }

        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            var next = -1;
            for (var i = 0; i < _buttons.Length; i++)
                if (_buttons[i].Contains(e.CanvasLocation))
                    next = i;
            if (next != _hovered)
            {
                _hovered = next;
                sender.Invalidate();
            }
            return base.RespondToMouseMove(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                for (var i = 0; i < _buttons.Length; i++)
                {
                    if (!_buttons[i].Contains(e.CanvasLocation))
                        continue;
                    var action = i;
                    sender.BeginInvoke(new Action(() => ((CalagoHubComponent)Owner).RunAction(action)));
                    return GH_ObjectResponse.Handled;
                }
            }
            return base.RespondToMouseDown(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e) =>
            GH_ObjectResponse.Handled;
    }
}
