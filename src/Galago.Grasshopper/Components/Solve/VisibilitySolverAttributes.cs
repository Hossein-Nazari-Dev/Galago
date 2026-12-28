using Galago.Grasshopper.Hub;
using System.Drawing.Drawing2D;
using Grasshopper.Kernel;
using System.Drawing;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel.Attributes;
using Galago.Core.Solvers;

namespace Galago.Grasshopper.Components;

internal sealed class VisibilitySolverAttributes(VisibilitySolverComponent owner) : GH_ComponentAttributes(owner)
{
    private RectangleF panel;

    protected override void Layout()
    {
        const float width = 230;
        const float padding = 6;
        var nativeBox = LayoutComponentBox(Owner);
        var height = Math.Max(nativeBox.Height, 116);
        m_innerBounds = new RectangleF(
            nativeBox.X + (nativeBox.Width - width) / 2,
            nativeBox.Y + (nativeBox.Height - height) / 2,
            width, height);

        LayoutInputParams(Owner, m_innerBounds);
        LayoutOutputParams(Owner, m_innerBounds);
        Bounds = LayoutBounds(Owner, m_innerBounds);
        panel = RectangleF.Inflate(m_innerBounds, -padding, -padding);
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

        var saved = graphics.Save();
        try
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            HubTheme.Box(graphics, panel, HubTheme.Ink, HubTheme.Ink, 6);
            graphics.TranslateTransform(panel.Left, panel.Top + (panel.Height - 104) / 2);
            DrawPanel(graphics);
        }
        finally { graphics.Restore(saved); }
    }

    private void DrawPanel(Graphics g)
    {
        using var title = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        using var label = HubTheme.Font(10);
        using var text = new SolidBrush(HubTheme.Surface);
        using var accent = new SolidBrush(HubTheme.AccentWeak);
        using var muted = new SolidBrush(HubTheme.Border);
        using var rule = new Pen(Color.FromArgb(70, HubTheme.Border));
        using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap };
        using var right = new StringFormat(format) { Alignment = StringAlignment.Far };
        var state = owner.Locked ? "Disabled" : owner.RuntimeMessageLevel switch
        {
            GH_RuntimeMessageLevel.Error => "Error",
            GH_RuntimeMessageLevel.Warning => "Warning",
            _ => owner.SolveState
        };
        var active = !owner.Locked && owner.HasResults;
        var graph = owner.Kind is null;
        g.DrawString(owner.Name, title, text, 7, 4);
        g.DrawLine(rule, 9, 24, 209, 24);
        if (!graph && !owner.Locked &&
            (owner.LiveProgress is not null || owner.PublicationStatus is not null || state == "Computing"))
        {
            // Advance with the solver's existing host-thread repaint snapshots.
            const float length = 22;
            var phase = (float)(owner.LiveElapsed.TotalMilliseconds % 1600 / 1600);
            var x = 9 + (200 - length) * phase;
            using var activity = new Pen(HubTheme.AccentWeak, 1.5f);
            g.DrawLine(activity, x, 24, x + length, 24);
        }
        HubTheme.Box(g, new RectangleF(8, 29, 70, 70), HubTheme.AccentDark, HubTheme.AccentDark, 5);
        var plot = owner.Locked ? null : owner.Plot;
        if (graph && !owner.Locked)
        {
            var saved = g.Save();
            g.TranslateTransform(43, 64);
            var checking = owner.PublicationStatus is null && owner.LiveProgress?.Stage == SolveStage.CheckingPairs;
            GraphActivityPlot.Draw(g, checking ? owner.LivePairElapsed : null);
            g.Restore(saved);
        }
        else if (plot is null)
        {
            g.DrawEllipse(rule, 21, 42, 44, 44);
            g.DrawLine(rule, 16, 64, 70, 64);
            g.DrawLine(rule, 43, 37, 43, 91);
        }
        else
        {
            var saved = g.Save();
            g.TranslateTransform(43, 64);
            plot.Draw(g);
            g.Restore(saved);
        }
        if (plot is not null)
            g.DrawString(plot.Caption, label, muted, new RectangleF(139, 8, 71, 14), right);

        void Row(int y, string name, string value, Brush ink)
        {
            g.DrawString(name, label, muted, 85, y);
            g.DrawString(value, label, ink, new RectangleF(132, y, 78, 14), right);
        }

        void DrawProgressBar(double fraction)
        {
            var progressBar = new RectangleF(85, 94, 125, 4);
            g.FillRectangle(muted, progressBar);
            if (fraction > 0)
                g.FillRectangle(accent, progressBar.X, progressBar.Y, (float)fraction * progressBar.Width, progressBar.Height);
        }

        if (!owner.Locked && owner.PublicationStatus is { } publication)
        {
            g.DrawString(publication, label, accent, 85, 30);
            Row(44, "Elapsed", FormatTime(owner.LiveElapsed.TotalSeconds), text);
            return;
        }

        if (!owner.Locked && owner.LiveProgress is { } progress)
        {
            if (graph)
            {
                var pairFraction = progress.TotalPairs > 0 ? (double)progress.CheckedPairs / progress.TotalPairs : 0;
                var graphStage = progress.Stage switch
                {
                    SolveStage.Preparing => "Preparing obstacles",
                    SolveStage.BuildingGraph => "Building graph",
                    _ => $"Checking pairs {pairFraction:P1}"
                };
                g.DrawString(graphStage, label, accent, 85, 30);
                Row(42, "Checked", $"{progress.CheckedPairs:N0}", text);
                Row(54, "Total", $"{progress.TotalPairs:N0}", text);
                Row(66, "Elapsed", FormatTime(owner.LiveElapsed.TotalSeconds), text);
                var checkingSeconds = owner.LivePairElapsed.TotalSeconds;
                var minimumSample = Math.Clamp(progress.TotalPairs / 4, 1, 8);
                if (progress.Stage == SolveStage.CheckingPairs &&
                    progress.CheckedPairs >= minimumSample && pairFraction < 1 && checkingSeconds >= 1)
                    Row(78, "Pair ETA", $"~{FormatTime(checkingSeconds * (1 - pairFraction) / pairFraction)}", text);
                DrawProgressBar(pairFraction);
                return;
            }

            var stage = progress.Stage switch
            {
                SolveStage.Preparing => "Preparing obstacles",
                SolveStage.Refining => "Refining boundary",
                SolveStage.BuildingBoundary => "Building boundary",
                _ => "Tracing rays"
            };
            g.DrawString(stage, label, accent, 85, 30);
            Row(42, "Observers", $"{progress.CompletedObservers:N0} / {progress.TotalObservers:N0}", text);
            Row(54, "Elapsed", FormatTime(owner.LiveElapsed.TotalSeconds), text);

            var fraction = progress.TotalRays > 0 ? (double)progress.TracedRays / progress.TotalRays : 0;
            if (progress.TotalRays > 0)
                Row(66, "Base rays", $"{fraction:P0}", text);
            var showEstimate = progress.Stage == SolveStage.Tracing &&
                fraction is >= 0.01 and < 1 && owner.LiveElapsed.TotalSeconds >= 1;
            if (showEstimate)
                Row(78, "Ray ETA", $"~{FormatTime(owner.LiveElapsed.TotalSeconds * (1 - fraction) / fraction)}", text);

            DrawProgressBar(fraction);
            return;
        }

        g.DrawString(state, label, state == "Solved" || state == "Computing" ? accent : muted, 85, 30);
        if (!active) return;
        Row(44, "Time", $"{owner.SolveMilliseconds:N0} ms", text);
        Row(58, graph ? "Nodes" : "Observers", $"{owner.ObserverCount:N0}", text);
        Row(72, graph ? "Edges" : "Rays", $"{(graph ? owner.EdgeCount : owner.RayCount):N0}", text);
        if (owner.Refined) Row(86, "Refined", $"+{owner.AddedRays:N0}", accent);
        else if (owner.ResultRunId is Guid runId) Row(86, "Run ID", runId.ToString("N")[..8], text);
    }

    private static string FormatTime(double seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes}:{time.Seconds:00}";
    }
}
