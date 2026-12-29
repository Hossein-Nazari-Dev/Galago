using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Galago.Grasshopper.Hub;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Timer = System.Windows.Forms.Timer;

namespace Galago.Grasshopper.Components;

public sealed class GalagoHubComponent()
    : GalagoComponent("Galago HUB", "HUB", "Open the project page, component Wiki, or sample Grasshopper definitions.", "Utilities")
{
    public override Guid ComponentGuid => new("20BA6184-53D0-4A4F-9F6E-0F560FD7C54E");
    protected override void RegisterInputParams(GH_InputParamManager pManager) { }
    protected override void RegisterOutputParams(GH_OutputParamManager pManager) { }
    protected override void SolveInstance(IGH_DataAccess access) { }
    public override void CreateAttributes() => m_attributes = new HubAttributes(this);

    private sealed class HubAttributes(GalagoHubComponent owner) : GH_ComponentAttributes(owner)
    {
        private const float ClickAnimationMilliseconds = 220;
        private static Task<HubActions.SampleCheck>? sampleCheck;
        private static Task<string>? sampleDownload;
        private RectangleF projectButton;
        private RectangleF wikiButton;
        private RectangleF samplesButton;
        private RectangleF refreshButton;
        private RectangleF updateRow;
        private RectangleF hovered;
        private RectangleF pressed;
        private long refreshClickTime = -1000;
        private Timer? animationTimer;

        private static bool UpdateInProgress =>
            sampleCheck is { IsCompleted: false } || sampleDownload is { IsCompleted: false };

        private static HubActions.SampleCheck? OfferedUpdate => sampleDownload is null &&
            sampleCheck is { IsCompletedSuccessfully: true } check && check.Result.MissingSamples.Count > 0
            ? check.Result : null;

        private float ClickAnimation => Math.Clamp(1 - (Environment.TickCount64 - refreshClickTime) / ClickAnimationMilliseconds, 0, 1);

        protected override void Layout()
        {
            Bounds = new RectangleF(Pivot.X - 108, Pivot.Y - 23, 216, 174);
            m_innerBounds = Bounds;
            refreshButton = new RectangleF(Bounds.Right - 40, Bounds.Y + 9, 28, 28);
            projectButton = new RectangleF(Bounds.X + 12, Bounds.Y + 44, Bounds.Width - 24, 28);
            wikiButton = new RectangleF(projectButton.X, projectButton.Bottom + 6, projectButton.Width, projectButton.Height);
            samplesButton = new RectangleF(wikiButton.X, wikiButton.Bottom + 6, wikiButton.Width, wikiButton.Height);
            updateRow = new RectangleF(samplesButton.X, samplesButton.Bottom + 4, samplesButton.Width, 19);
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

            graphics.DrawString("Galago HUB", title, ink, new RectangleF(Bounds.X + 47, Bounds.Y + 10, 119, 26), format);
            var pulse = Owner.Locked ? 0 : ClickAnimation;
            DrawButton(refreshButton, pulse > 0 || UpdateInProgress);
            var rotation = !Owner.Locked && UpdateInProgress
                ? (float)(Environment.TickCount64 % 800) * (360f / 800)
                : 0;
            var scale = !Owner.Locked && pressed == refreshButton ? 0.78f : 1 - 0.22f * pulse * pulse;
            HubTheme.DrawRefresh(graphics, new PointF(refreshButton.X + 14, refreshButton.Y + 14),
                Owner.Locked ? HubTheme.Muted : HubTheme.AccentDark, rotation, scale);
            DrawLink(projectButton, "Project Page", false);
            DrawLink(wikiButton, "Wiki", false);
            DrawLink(samplesButton, "Sample Files", true);
            DrawUpdateStatus();

            graphics.Restore(state);

            void DrawButton(RectangleF button, bool highlighted = false)
            {
                var active = !Owner.Locked && (highlighted || hovered == button || pressed == button);
                HubTheme.Box(graphics, button, active ? HubTheme.AccentWeak : HubTheme.Background,
                    active ? HubTheme.AccentDark : HubTheme.Border, 6);
            }

            void DrawUpdateStatus()
            {
                var status = UpdateStatus();
                if (status.Length == 0) return;
                var canDownload = !Owner.Locked && OfferedUpdate is not null;
                if (canDownload) DrawButton(updateRow);
                using var statusFont = new Font(fontFamily, 11, canDownload ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                using var statusInk = new SolidBrush(canDownload ? HubTheme.AccentDark : HubTheme.Muted);
                using var statusFormat = new StringFormat(format) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                var textBounds = RectangleF.Inflate(updateRow, -8, 0);
                graphics.DrawString(status, statusFont, statusInk, textBounds, statusFormat);
            }

            void DrawLink(RectangleF button, string text, bool opensMenu)
            {
                DrawButton(button);
                var color = Owner.Locked ? HubTheme.Muted : HubTheme.AccentDark;
                using var buttonInk = new SolidBrush(color);
                using var arrow = new Pen(color, 1.2f);
                graphics.DrawString(text, label, buttonInk,
                    new RectangleF(button.X + 10, button.Y, button.Width - 32, button.Height), format);
                var right = button.Right - 11;
                var top = button.Y + 10;
                if (opensMenu)
                    graphics.DrawLines(arrow, [new PointF(right - 8, top + 2), new PointF(right - 4, top + 6), new PointF(right, top + 2)]);
                else
                {
                    graphics.DrawLine(arrow, right - 7, top + 7, right, top);
                    graphics.DrawLines(arrow, [new PointF(right - 5, top), new PointF(right, top), new PointF(right, top + 5)]);
                }
            }
        }

        private RectangleF LinkAt(PointF point)
        {
            if (refreshButton.Contains(point)) return refreshButton;
            if (projectButton.Contains(point)) return projectButton;
            if (wikiButton.Contains(point)) return wikiButton;
            if (samplesButton.Contains(point)) return samplesButton;
            if (OfferedUpdate is not null && updateRow.Contains(point)) return updateRow;
            return RectangleF.Empty;
        }

        public override void SetupTooltip(PointF point, GH_TooltipDisplayEventArgs e)
        {
            if (refreshButton.Contains(point))
            {
                e.Title = "Check for Updates";
                e.Description = "Check for new samples and choose whether to download them.";
            }
            else if (updateRow.Contains(point) && UpdateStatus() is { Length: > 0 } status)
            {
                e.Title = status;
                if (OfferedUpdate is not null)
                    e.Description = "Save the new definitions to the Galago sample folder.";
                else if (sampleCheck is { IsCompletedSuccessfully: true } check && check.Result.Error is not null)
                    e.Description = "Check your connection and access to the sample repository, then try again.";
            }
            else base.SetupTooltip(point, e);
        }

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
                if (button == refreshButton) StartUpdateCheck(sender);
                else if (button == updateRow) StartSampleDownload(sender);
                else if (button == projectButton) DeferCanvasAction(sender, HubActions.OpenProjectPage);
                else if (button == wikiButton) DeferCanvasAction(sender, HubActions.OpenWiki);
                else if (button == samplesButton) DeferCanvasAction(sender, () => ShowSampleMenu(sender));
            }
            return GH_ObjectResponse.Release;
        }

        private bool CanUseCanvas(GH_Canvas canvas) => !canvas.IsDisposed && !canvas.Disposing &&
            canvas.IsHandleCreated && Owner.OnPingDocument() is { } document && ReferenceEquals(document, canvas.Document);

        private void DeferCanvasAction(GH_Canvas canvas, Action action)
        {
            if (!CanUseCanvas(canvas)) return;
            canvas.BeginInvoke(new Action(() =>
            {
                if (CanUseCanvas(canvas)) action();
            }));
        }

        private void StartUpdateCheck(GH_Canvas canvas)
        {
            refreshClickTime = Environment.TickCount64;
            if (!UpdateInProgress)
            {
                sampleDownload = null;
                sampleCheck = HubActions.CheckForUpdatesAsync(HubActions.GetInstalledSampleDirectory(Owner));
            }
            AnimateUpdates(canvas);
        }

        private void StartSampleDownload(GH_Canvas canvas)
        {
            if (OfferedUpdate is not { } update) return;
            sampleDownload = HubActions.DownloadSamplesAsync(update, HubActions.GetInstalledSampleDirectory(Owner));
            AnimateUpdates(canvas);
        }

        private static string UpdateStatus()
        {
            if (sampleDownload is { } download)
            {
                if (!download.IsCompleted) return "Downloading samples...";
                if (download.Exception is { } error) System.Diagnostics.Debug.WriteLine(error);
                return download.IsCompletedSuccessfully ? download.Result : "Could not download samples";
            }
            if (sampleCheck is not { } check) return "";
            if (!check.IsCompleted) return "Checking for updates...";
            if (check.Exception is { } failure) System.Diagnostics.Debug.WriteLine(failure);
            if (!check.IsCompletedSuccessfully) return "Could not check for updates";
            var result = check.Result;
            return result.Error ?? (result.MissingSamples.Count switch
            {
                0 => "No new sample files",
                1 => "Download 1 new sample",
                var count => $"Download {count} new samples"
            });
        }

        private void ShowSampleMenu(GH_Canvas canvas)
        {
            var anchor = canvas.Viewport.ProjectRectangle(samplesButton);
            var installedDirectory = HubActions.GetInstalledSampleDirectory(Owner);
            var userDirectory = HubActions.UserSampleDirectory;
            var menu = new ContextMenuStrip
            {
                Renderer = HubTheme.CreateMenuRenderer(),
                BackColor = HubTheme.Surface,
                ForeColor = HubTheme.AccentDark,
                MinimumSize = new Size(Math.Max(180, (int)anchor.Width), 0)
            };
            menu.Closed += (_, _) =>
            {
                // Rhino's WinForms menu filter can still use the handle after Closed returns.
                var cleanup = new Timer { Interval = 1 };
                cleanup.Tick += (_, _) =>
                {
                    cleanup.Dispose();
                    menu.Dispose();
                };
                cleanup.Start();
            };
            foreach (var (title, fileName) in HubActions.SampleFiles)
            {
                var item = new ToolStripMenuItem(title) { ToolTipText = fileName };
                item.Click += (_, _) => DeferCanvasAction(canvas, async () =>
                    await HubActions.DownloadSampleAsync(fileName, Directory.Exists(userDirectory)
                        ? userDirectory : Directory.Exists(installedDirectory) ? installedDirectory : null));
                menu.Items.Add(item);
            }
            if (menu.Items.Count == 0)
                menu.Items.Add(new ToolStripMenuItem("No sample files found") { Enabled = false });

            var hasLocalFolder = Directory.Exists(installedDirectory);
            var hasDownloads = Directory.Exists(userDirectory);
            if (hasLocalFolder || hasDownloads) menu.Items.Add(new ToolStripSeparator());
            if (hasLocalFolder)
                menu.Items.Add("Open Local Folder", null, (_, _) =>
                    DeferCanvasAction(canvas, () => HubActions.OpenSampleDirectory(installedDirectory!)));
            if (hasDownloads)
                menu.Items.Add("Open Downloaded Samples", null, (_, _) =>
                    DeferCanvasAction(canvas, () => HubActions.OpenSampleDirectory(userDirectory)));
            menu.Show(canvas, Point.Round(new PointF(anchor.Left, anchor.Bottom + 3)));
        }

        private void AnimateUpdates(GH_Canvas canvas)
        {
            if (!CanUseCanvas(canvas)) return;
            InvalidatePanel();
            if (animationTimer is not null) return;
            var timer = new Timer { Interval = 30 };
            animationTimer = timer;
            timer.Tick += (_, _) =>
            {
                var attached = CanUseCanvas(canvas);
                if (attached) InvalidatePanel();
                if (!attached || (!UpdateInProgress && ClickAnimation == 0))
                {
                    timer.Dispose();
                    animationTimer = null;
                }
            };
            timer.Start();

            void InvalidatePanel()
            {
                var bounds = Rectangle.Ceiling(canvas.Viewport.ProjectRectangle(Bounds));
                bounds.Inflate(2, 2);
                canvas.Invalidate(bounds);
            }
        }

        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e) =>
            GH_ObjectResponse.Handled;
    }
}
