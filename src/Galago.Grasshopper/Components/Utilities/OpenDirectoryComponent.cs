using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Galago.Grasshopper.Hub;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class OpenDirectoryComponent()
    : GalagoComponent("Open Directory", "OpenDir", "Click Open to browse one folder in Windows Explorer.", "Utilities")
{
    private string? folder;

    public override Guid ComponentGuid => new("D315E006-5B63-4197-AFC5-EFE8A65C468D");
    public override void CreateAttributes() => m_attributes = new OpenAttributes(this);

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddTextParameter("Folder", "Folder", "One absolute directory path, such as Folder from Visibility Scene.", GH_ParamAccess.tree);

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
        if (paths.DataCount != 1)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Select a single folder to open.");
            return;
        }

        var path = paths.get_FirstItem(true)?.Value?.Trim();
        if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) || !Directory.Exists(path))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Provide the full path of an existing folder.");
            return;
        }
        folder = Path.GetFullPath(path);
    }

    internal static ProcessStartInfo ExplorerCommand(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !Directory.Exists(path))
            throw new DirectoryNotFoundException("The selected folder is missing or inaccessible.");
        var explorer = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows), "explorer.exe");
        return new ProcessStartInfo(explorer) { UseShellExecute = false, ArgumentList = { path } };
    }

    private void Open(string path)
    {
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
        private RectangleF button;

        protected override void Layout()
        {
            var box = LayoutComponentBox(Owner);
            m_innerBounds = new RectangleF(box.X + (box.Width - 64) / 2, box.Y, 64, box.Height);
            LayoutInputParams(Owner, m_innerBounds);
            LayoutOutputParams(Owner, m_innerBounds);
            Bounds = LayoutBounds(Owner, m_innerBounds);
            button = RectangleF.Inflate(m_innerBounds, -4, -4);
        }

        protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
            {
                base.Render(canvas, g, channel);
                return;
            }
            RenderComponentCapsule(canvas, g, true, false, true, true, true, false);
            var active = !owner.Locked && owner.folder != null;
            HubTheme.Box(g, button, active ? HubTheme.AccentDark : HubTheme.Background, HubTheme.Border, 4);
            using var brush = new SolidBrush(active ? HubTheme.Surface : HubTheme.Ink);
            using var font = new Font("Segoe UI", 11, FontStyle.Bold, GraphicsUnit.Pixel);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Open", font, brush, button, format);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (!owner.Locked && owner.folder is string path && e.Button == MouseButtons.Left && button.Contains(e.CanvasLocation))
            {
                owner.Open(path);
                return GH_ObjectResponse.Handled;
            }
            return base.RespondToMouseDown(canvas, e);
        }
    }
}
