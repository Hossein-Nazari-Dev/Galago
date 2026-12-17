using System.Drawing;
using Galago.Grasshopper.Hub;
using GH_IO.Serialization;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class RunToggleComponent()
    : GalagoComponent("Run Toggle", "Run Toggle", "Switch a Galago solver on. Auto Reset turns it off after a run.", "3 Solve", "isovist_2d_solver.png")
{
    private bool enabled;
    private bool autoReset = true;
    private GH_Document? pendingReset;

    public override Guid ComponentGuid => new("95A66C3D-6C77-4DF7-9560-2CFED331F5A2");
    public override void CreateAttributes() => m_attributes = new RunToggleAttributes(this);
    protected override void RegisterInputParams(GH_InputParamManager p) { }
    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddBooleanParameter("Run", "Run", "Connect directly to Run on a Galago solver.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        da.SetData(0, enabled);
        if (autoReset && Params.Output[0].Recipients.Count > 1)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Auto Reset requires one direct connection to a solver's Run input.");
    }

    internal static void ResetAfterSolution(IGH_Param run)
    {
        if (run.SourceCount != 1 || run.Sources[0] is not { } source ||
            source.Attributes.Parent?.DocObject is not RunToggleComponent toggle ||
            !toggle.enabled || !toggle.autoReset || source.Recipients.Count != 1 ||
            toggle.pendingReset is not null || toggle.OnPingDocument() is not { } document)
            return;

        toggle.pendingReset = document;
        document.SolutionEnd += toggle.OnSolutionEnd;
    }

    private void OnSolutionEnd(object sender, GH_SolutionEventArgs args)
    {
        DetachReset();
        enabled = false;
        // Change the source value without expiring the completed solver's results.
        foreach (var item in Params.Output[0].VolatileData.AllData(true))
            if (item is GH_Boolean value) value.Value = false;
        global::Grasshopper.Instances.ActiveCanvas?.Invalidate();
    }

    private void DetachReset()
    {
        if (pendingReset is { } document) document.SolutionEnd -= OnSolutionEnd;
        pendingReset = null;
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        DetachReset();
        base.RemovedFromDocument(document);
    }

    protected override void AppendAdditionalComponentMenuItems(ToolStripDropDown menu)
    {
        base.AppendAdditionalComponentMenuItems(menu);
        Menu_AppendItem(menu, "Auto Reset", (_, _) => SetMode(true), true, autoReset);
        Menu_AppendItem(menu, "Stay On", (_, _) => SetMode(false), true, !autoReset);
    }

    private void SetMode(bool reset)
    {
        if (autoReset == reset) return;
        RecordUndoEvent("Change run mode");
        autoReset = reset;
        global::Grasshopper.Instances.ActiveCanvas?.Invalidate();
    }

    public override bool Write(GH_IWriter writer)
    {
        writer.SetBoolean("AutoReset", autoReset);
        writer.SetBoolean("StayOnValue", !autoReset && enabled);
        return base.Write(writer);
    }

    public override bool Read(GH_IReader reader)
    {
        reader.TryGetBoolean("AutoReset", ref autoReset);
        reader.TryGetBoolean("StayOnValue", ref enabled);
        return base.Read(reader);
    }

    private sealed class RunToggleAttributes(RunToggleComponent owner) : GH_ComponentAttributes(owner)
    {
        private RectangleF track;
        private float pressX;
        private bool dragging;

        protected override void Layout()
        {
            var box = LayoutComponentBox(Owner);
            m_innerBounds = new RectangleF(box.X, box.Y, 68, 30);
            LayoutOutputParams(Owner, m_innerBounds);
            Bounds = LayoutBounds(Owner, m_innerBounds);
            track = RectangleF.Inflate(m_innerBounds, -7, -6);
        }

        protected override void Render(GH_Canvas canvas, Graphics g, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
            {
                base.Render(canvas, g, channel);
                return;
            }
            HubTheme.Box(g, m_innerBounds, HubTheme.Surface, Selected ? HubTheme.AccentDark : HubTheme.Border, m_innerBounds.Height / 2);
            RenderComponentCapsule(canvas, g, false, false, false, true, false, false);
            HubTheme.Box(g, track, owner.enabled ? HubTheme.AccentDark : HubTheme.Border, HubTheme.Border, 9);
            using var knob = new SolidBrush(HubTheme.Surface);
            g.FillEllipse(knob, owner.enabled ? track.Right - 16 : track.Left + 2, track.Top + 2, 14, 14);
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (owner.Locked || e.Button != MouseButtons.Left || !track.Contains(e.CanvasLocation))
                return base.RespondToMouseDown(canvas, e);
            pressX = e.CanvasLocation.X;
            dragging = true;
            return GH_ObjectResponse.Capture;
        }

        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas canvas, GH_CanvasMouseEvent e)
        {
            if (dragging && e.Button == MouseButtons.Left)
            {
                dragging = false;
                if (owner.Locked) return GH_ObjectResponse.Release;
                var x = e.CanvasLocation.X;
                var next = Math.Abs(x - pressX) < 4 ? !owner.enabled : x > track.Left + track.Width / 2;
                if (next != owner.enabled)
                {
                    owner.RecordUndoEvent("Change run toggle");
                    owner.enabled = next;
                    owner.ExpireSolution(true);
                }
                return GH_ObjectResponse.Release;
            }
            return base.RespondToMouseUp(canvas, e);
        }
    }
}
