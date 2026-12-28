using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Galago.Grasshopper.Hub;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class OpenDirectoryComponent()
    : GalagoComponent("Open Directory", "OpenDir", "Click Open to browse one folder in Windows Explorer.", "Utilities", "open_directory.png")
{
    private string? folder;

    public override Guid ComponentGuid => new("D315E006-5B63-4197-AFC5-EFE8A65C468D");
    public override void CreateAttributes() => m_attributes = new OpenAttributes(this);

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddTextParameter("Folder", "Folder", "One absolute directory path, such as Folder from Scene.", GH_ParamAccess.tree);

    protected override void RegisterOutputParams(GH_OutputParamManager p) { }

    public override void ClearData()
    {
        folder = null;
        base.ClearData();
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        folder = null;
        if (da.GetDataTree<GH_String>(0, out var paths)) SetFolder(paths);
    }

    internal void SetFolder(global::Grasshopper.Kernel.Data.GH_Structure<GH_String> paths)
    {
        folder = null;
        string? candidate = null;
        foreach (var item in paths.AllData(true))
        {
            var path = (item as GH_String)?.Value?.Trim();
            if (path is { Length: >= 2 } && path[0] == '"' && path[^1] == '"')
                path = path[1..^1].Trim();
            if (string.IsNullOrEmpty(path)) continue;

            try
            {
                if (!Path.IsPathFullyQualified(path))
                    throw new ArgumentException("Expected an absolute path.");
                path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Provide the full path of a folder.");
                return;
            }
            if (candidate is not null && !string.Equals(candidate, path, StringComparison.OrdinalIgnoreCase))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Multiple folders received. Select one folder to open.");
                return;
            }
            candidate = path;
        }

        if (candidate is null)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Connect a Folder output or provide a folder path.");
            return;
        }
        if (!Directory.Exists(candidate))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The selected folder does not exist or cannot be accessed.");
            return;
        }
        folder = candidate;
    }

    internal static ProcessStartInfo ExplorerCommand(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !Directory.Exists(path))
            throw new DirectoryNotFoundException("The selected folder is missing or inaccessible.");
        return new ProcessStartInfo(path) { UseShellExecute = true, Verb = "open" };
    }

    private void Open(string path)
    {
        if (Locked || folder != path) return;
        try
        {
            using var process = Process.Start(ExplorerCommand(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Cannot open folder. {ex.Message}");
            OnDisplayExpired(true);
        }
    }

    private sealed class OpenAttributes(OpenDirectoryComponent owner) : GH_ComponentAttributes(owner)
    {
        private const float PortWidth = 12;
        private const float PortHeight = 18;
        private const float PortOffset = 2;
        private RectangleF button;
        private bool hovered;
        private string? pressedFolder;

        protected override void Layout()
        {
            var box = LayoutComponentBox(Owner);
            const float width = 176;
            const float height = 88;
            m_innerBounds = new RectangleF(box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2, width, height);
            // Keep the native wire endpoint on the card instead of outside a separate label.
            var input = Owner.Params.Input[0].Attributes;
            var portX = m_innerBounds.Left - PortOffset;
            var portY = m_innerBounds.Top + height / 2;
            input.Bounds = new RectangleF(portX, portY - PortHeight / 2, PortWidth, PortHeight);
            input.Pivot = new PointF(portX + PortWidth / 2, portY);
            Bounds = LayoutBounds(Owner, m_innerBounds);
            button = new RectangleF(m_innerBounds.X + 11, m_innerBounds.Bottom - 37, width - 22, 27);
        }

        protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
            {
                base.Render(canvas, g, channel);
                return;
            }
            DrawCard(g);
        }

        private void DrawCard(Graphics g)
        {
            var state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var body = m_innerBounds;
                HubTheme.Box(g, body, HubTheme.Surface, Selected ? HubTheme.AccentDark : HubTheme.Border, 9, Selected ? 2 : 1);
                var family = SystemFonts.MessageBoxFont?.FontFamily ?? FontFamily.GenericSansSerif;
                using var title = new Font(family, 13, FontStyle.Bold, GraphicsUnit.Pixel);
                using var label = new Font(family, 11, FontStyle.Regular, GraphicsUnit.Pixel);
                using var text = new SolidBrush(HubTheme.AccentDark);
                using var muted = new SolidBrush(HubTheme.Muted);
                using var format = new StringFormat { LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisPath, FormatFlags = StringFormatFlags.NoWrap };
                using var icon = IconLoader.Load("open_directory.png");
                if (icon is not null)
                    g.DrawImage(icon, new RectangleF(body.X + 11, body.Y + 8, 20, 20));
                g.DrawString("Open Directory", title, text, new RectangleF(body.X + 38, body.Y + 7, body.Width - 49, 22), format);
                var path = owner.Locked ? "Disabled" : owner.folder ??
                    (Owner.Params.Input[0].SourceCount > 0 ? "No folder ready" : "Connect Folder");
                g.DrawString(path, label, muted, new RectangleF(body.X + 15, body.Y + 35, body.Width - 26, 16), format);

                var grip = Owner.Params.Input[0].Attributes.InputGrip;
                var socket = new RectangleF(grip.X - 4.5f, grip.Y - 4.5f, 9, 9);
                using var surface = new SolidBrush(HubTheme.Surface);
                using var socketBorder = new Pen(owner.Locked ? HubTheme.Muted : HubTheme.AccentDark, 2);
                g.FillEllipse(surface, socket);
                g.DrawEllipse(socketBorder, socket);

                var enabled = !owner.Locked && owner.folder is not null;
                var highlighted = enabled && (hovered || pressedFolder is not null);
                HubTheme.Box(g, button, highlighted ? HubTheme.AccentWeak : enabled ? HubTheme.AccentDark : HubTheme.Background,
                    enabled ? HubTheme.AccentDark : HubTheme.Border, 5);
                format.Alignment = StringAlignment.Center;
                g.DrawString("Open", label, enabled ? highlighted ? text : surface : muted, button, format);
            }
            finally { g.Restore(state); }
        }

        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            var overButton = !owner.Locked && owner.folder is not null && button.Contains(e.CanvasLocation);
            if (hovered != overButton)
            {
                hovered = overButton;
                canvas.Invalidate();
            }
            return base.RespondToMouseMove(canvas, e);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (!owner.Locked && owner.folder is string path && e.Button == MouseButtons.Left && button.Contains(e.CanvasLocation))
            {
                pressedFolder = path;
                canvas.Invalidate();
                return GH_ObjectResponse.Capture;
            }
            return base.RespondToMouseDown(canvas, e);
        }

        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (pressedFolder is not string path || e.Button != MouseButtons.Left)
                return base.RespondToMouseUp(canvas, e);

            pressedFolder = null;
            canvas.Invalidate();
            if (!owner.Locked && button.Contains(e.CanvasLocation))
                canvas.BeginInvoke(new Action(() => owner.Open(path)));
            return GH_ObjectResponse.Release;
        }
    }
}
