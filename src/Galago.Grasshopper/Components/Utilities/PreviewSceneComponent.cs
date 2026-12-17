using System.Drawing;
using Galago.Core.Obstacles;
using Galago.Grasshopper.Hub;
using Galago.Grasshopper.Parameters;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Rhino.Display;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class PreviewSceneComponent()
    : GalagoComponent("Preview Scene", "SceneView", "Color scene obstacles by their effect on visibility.", "Utilities", "environment.png")
{
    internal static readonly Color OpaqueColor = Color.FromArgb(16, 44, 75);
    internal static readonly Color TransparentColor = Color.FromArgb(112, 156, 184);
    internal static readonly Color PlantColor = Color.FromArgb(86, 128, 94);

    private readonly List<(PreparedObstacle Part, BoundingBox Bounds)> parts = [];
    private BoundingBox bounds = BoundingBox.Empty;

    public override Guid ComponentGuid => new("D9EAD723-5455-4A94-9D63-343B26D2A741");
    public override bool IsPreviewCapable => true;
    public override BoundingBox ClippingBox => bounds;
    public override void CreateAttributes() => m_attributes = new PreviewSceneAttributes(this);

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect Visibility Scene or Read JSON.", GH_ParamAccess.item);

    protected override void RegisterOutputParams(GH_OutputParamManager p) { }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        SceneGoo? input = null;
        if (!da.GetData(0, ref input) || input?.Value is not { } scene) return;
        foreach (var obstacle in scene.Obstacles)
        for (var index = 0; index < obstacle.Parts.Count; index++)
        {
            var box = obstacle.Parts[index].Geometry.GetBoundingBox(false);
            parts.Add((new PreparedObstacle(obstacle, index), box));
            bounds.Union(box);
        }
    }

    public override void DrawViewportMeshes(IGH_PreviewArgs args)
    {
        if (Hidden || Locked || parts.Count == 0) return;
        using var opaque = new DisplayMaterial(OpaqueColor);
        using var transparent = new DisplayMaterial(TransparentColor, 0.65);
        using var plant = new DisplayMaterial(PlantColor);
        using var porous = new DisplayMaterial(PlantColor, 0.25);
        foreach (var (part, _) in parts)
        {
            var material = part.ObstacleType == "tree" ? (part.IsPorous ? porous : plant)
                : part.Transmission == 1 ? transparent : opaque;
            if (part.Brep is { } brep) args.Display.DrawBrepShaded(brep, material);
            if (part.Mesh is { } mesh) args.Display.DrawMeshShaded(mesh, material);
        }
    }

    public override void DrawViewportWires(IGH_PreviewArgs args)
    {
        if (Hidden || Locked) return;
        foreach (var (part, box) in parts)
        {
            var color = part.ObstacleType == "tree" ? PlantColor : part.Transmission == 1 ? TransparentColor : OpaqueColor;
            if (part.Brep is { } brep) args.Display.DrawBrepWires(brep, color);
            if (part.Mesh is { } mesh) args.Display.DrawMeshWires(mesh, color);
            if (part.IsPorous && box.IsValid)
                args.Display.DrawDot(new Point3d(box.Center.X, box.Center.Y, box.Max.Z), $"{part.Transmission:P0}", PlantColor, Color.White);
        }
    }

    public override void ClearData()
    {
        ClearPreview();
        base.ClearData();
    }

    protected override void BeforeSolveInstance()
    {
        ClearPreview();
        base.BeforeSolveInstance();
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        ClearPreview();
        base.RemovedFromDocument(document);
    }

    private void ClearPreview()
    {
        foreach (var (part, _) in parts) part.Dispose();
        parts.Clear();
        bounds = BoundingBox.Empty;
    }
}

internal sealed class PreviewSceneAttributes(PreviewSceneComponent owner) : GH_ComponentAttributes(owner)
{
    protected override void Layout()
    {
        var box = LayoutComponentBox(Owner);
        m_innerBounds = new RectangleF(box.X + (box.Width - 114) / 2, box.Y + (box.Height - 70) / 2, 114, 70);
        LayoutInputParams(Owner, m_innerBounds);
        Bounds = LayoutBounds(Owner, m_innerBounds);
    }

    protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
    {
        if (channel != GH_CanvasChannel.Objects)
        {
            base.Render(canvas, graphics, channel);
            return;
        }

        RenderComponentCapsule(canvas, graphics, true, false, true, true, true, false);
        var panel = RectangleF.Inflate(m_innerBounds, -4, -4);
        HubTheme.Box(graphics, panel, HubTheme.Surface, HubTheme.Border, 4);
        using var title = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        using var label = HubTheme.Font(10);
        using var ink = new SolidBrush(HubTheme.Ink);
        graphics.DrawString("Preview Scene", title, ink, panel.X + 6, panel.Y + 3);
        Row("Opaque", PreviewSceneComponent.OpaqueColor, 19);
        Row("Transparent", PreviewSceneComponent.TransparentColor, 32);
        Row("Plant", PreviewSceneComponent.PlantColor, 45);

        void Row(string name, Color color, float offset)
        {
            using var swatch = new SolidBrush(color);
            graphics.FillRectangle(swatch, panel.X + 7, panel.Y + offset + 2, 8, 8);
            graphics.DrawString(name, label, ink, panel.X + 21, panel.Y + offset);
        }
    }
}
