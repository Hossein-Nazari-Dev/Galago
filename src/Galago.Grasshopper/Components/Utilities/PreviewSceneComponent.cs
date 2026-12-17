using System.Drawing;
using Galago.Core.Obstacles;
using Galago.Core.Observers;
using Galago.Grasshopper.Hub;
using Galago.Grasshopper.Parameters;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using GH_IO.Serialization;
using Rhino;
using Rhino.Display;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class PreviewSceneComponent()
    : GalagoComponent("Preview Scene", "SceneView", "Preview scene obstacles, observer eyes and sampled rays. Click a legend row to toggle a layer.", "Utilities", "environment.png")
{
    internal enum Layer { Opaque, Transparent, Plant, Observer, Ray }
    internal static readonly Color OpaqueColor = Color.FromArgb(16, 44, 75);
    internal static readonly Color TransparentColor = Color.FromArgb(112, 156, 184);
    internal static readonly Color PlantColor = Color.FromArgb(86, 128, 94);
    internal static readonly Color[] Colors =
        [OpaqueColor, TransparentColor, PlantColor, Color.DarkOrange, Color.FromArgb(126, 85, 154)];

    private readonly List<(PreparedObstacle Part, BoundingBox Bounds)> parts = [];
    private readonly List<IObserver> observers = [];
    private BoundingBox bounds = BoundingBox.Empty;
    private BoundingBox rayBounds = BoundingBox.Empty;
    private int visibleLayers = 0b01111;

    public override Guid ComponentGuid => new("D9EAD723-5455-4A94-9D63-343B26D2A741");
    public override bool IsPreviewCapable => true;
    public override BoundingBox ClippingBox => IsVisible(Layer.Ray) ? BoundingBox.Union(bounds, rayBounds) : bounds;
    public override void CreateAttributes() => m_attributes = new PreviewSceneAttributes(this);

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect Visibility Scene or Read JSON.", GH_ParamAccess.item);

    protected override void RegisterOutputParams(GH_OutputParamManager p) { }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        SceneGoo? input = null;
        if (!da.GetData(0, ref input) || input?.Value is not { } scene) return;
        foreach (var observer in scene.Observers)
        {
            if (scene.ExcludedObserverIds.Contains(observer.ObserverId)) continue;
            observers.Add(observer);
            bounds.Union(observer.Eye);
            if (observer.SampledFov is not { } sampled) continue;
            var depth = sampled.Fov.Depth;
            var offset = new Vector3d(depth, depth, depth);
            rayBounds.Union(new BoundingBox(observer.Eye - offset, observer.Eye + offset));
        }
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
            var layer = ObstacleLayer(part);
            if (!IsVisible(layer)) continue;
            var material = layer == Layer.Plant ? (part.IsPorous ? porous : plant)
                : layer == Layer.Transparent ? transparent : opaque;
            if (part.Brep is { } brep) args.Display.DrawBrepShaded(brep, material);
            if (part.Mesh is { } mesh) args.Display.DrawMeshShaded(mesh, material);
        }
    }

    public override void DrawViewportWires(IGH_PreviewArgs args)
    {
        if (Hidden || Locked) return;
        foreach (var (part, box) in parts)
        {
            var layer = ObstacleLayer(part);
            if (!IsVisible(layer)) continue;
            var color = Colors[(int)layer];
            if (part.Brep is { } brep) args.Display.DrawBrepWires(brep, color);
            if (part.Mesh is { } mesh) args.Display.DrawMeshWires(mesh, color);
            if (part.IsPorous && box.IsValid)
                args.Display.DrawDot(new Point3d(box.Center.X, box.Center.Y, box.Max.Z), $"{part.Transmission:P0}", PlantColor, Color.White);
        }
        if (IsVisible(Layer.Ray))
            foreach (var observer in observers)
                if (observer.SampledFov is { } sampled)
                    args.Display.DrawLines(PovPreviewGeometry.SampledRays(sampled, observer.Eye), Colors[(int)Layer.Ray]);
        if (IsVisible(Layer.Observer))
            foreach (var observer in observers)
                args.Display.DrawPoint(observer.Eye, PointStyle.RoundSimple, 5, Colors[(int)Layer.Observer]);
    }

    private static Layer ObstacleLayer(PreparedObstacle part) => part.ObstacleType == "tree" ? Layer.Plant
        : part.Transmission == 1 ? Layer.Transparent : Layer.Opaque;

    internal bool IsVisible(Layer layer) => (visibleLayers & (1 << (int)layer)) != 0;

    internal void ToggleLayer(Layer layer)
    {
        RecordUndoEvent("Toggle scene preview layer");
        visibleLayers ^= 1 << (int)layer;
        RhinoDoc.ActiveDoc?.Views.Redraw();
    }

    public override bool Write(GH_IWriter writer)
    {
        writer.SetInt32("VisibleLayers", visibleLayers);
        return base.Write(writer);
    }

    public override bool Read(GH_IReader reader)
    {
        visibleLayers = 0b01111;
        reader.TryGetInt32("VisibleLayers", ref visibleLayers);
        return base.Read(reader);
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
        observers.Clear();
        bounds = BoundingBox.Empty;
        rayBounds = BoundingBox.Empty;
    }
}

internal sealed class PreviewSceneAttributes(PreviewSceneComponent owner) : GH_ComponentAttributes(owner)
{
    private static readonly PreviewSceneComponent.Layer[] Layers = Enum.GetValues<PreviewSceneComponent.Layer>();
    private RectangleF panel;

    protected override void Layout()
    {
        var box = LayoutComponentBox(Owner);
        m_innerBounds = new RectangleF(box.X + (box.Width - 114) / 2, box.Y + (box.Height - 94) / 2, 114, 94);
        LayoutInputParams(Owner, m_innerBounds);
        Bounds = LayoutBounds(Owner, m_innerBounds);
        panel = RectangleF.Inflate(m_innerBounds, -4, -4);
    }

    protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
    {
        if (channel != GH_CanvasChannel.Objects)
        {
            base.Render(canvas, graphics, channel);
            return;
        }

        RenderComponentCapsule(canvas, graphics, true, false, true, true, true, false);
        HubTheme.Box(graphics, panel, HubTheme.Surface, HubTheme.Border, 4);
        using var title = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        using var label = HubTheme.Font(10);
        using var ink = new SolidBrush(HubTheme.Ink);
        graphics.DrawString("Preview Scene", title, ink, panel.X + 6, panel.Y + 3);
        foreach (var layer in Layers)
        {
            var row = Row(layer);
            var color = PreviewSceneComponent.Colors[(int)layer];
            var swatchBounds = new RectangleF(row.Left + 3, row.Top + 2, 8, 8);
            using var swatch = new SolidBrush(color);
            using var outline = new Pen(color);
            if (owner.IsVisible(layer)) graphics.FillRectangle(swatch, swatchBounds);
            else graphics.DrawRectangle(outline, swatchBounds.X, swatchBounds.Y, swatchBounds.Width, swatchBounds.Height);
            graphics.DrawString(layer.ToString(), label, ink, row.Left + 17, row.Top);
        }
    }

    private RectangleF Row(PreviewSceneComponent.Layer layer) =>
        new(panel.Left + 4, panel.Top + 18 + (int)layer * 13, panel.Width - 8, 13);

    public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
    {
        if (!owner.Locked && e.Button == MouseButtons.Left)
            foreach (var layer in Layers)
                if (Row(layer).Contains(e.CanvasLocation))
                {
                    owner.ToggleLayer(layer);
                    canvas.Invalidate();
                    return GH_ObjectResponse.Handled;
                }
        return base.RespondToMouseDown(canvas, e);
    }
}
