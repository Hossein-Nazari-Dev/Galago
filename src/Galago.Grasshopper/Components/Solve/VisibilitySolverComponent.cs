using Galago.Core.Fov;
using System.Diagnostics;
using Galago.Core.Environment;
using Galago.Core.Solvers;
using Galago.Core.Results;
using Galago.Grasshopper.Scenes;
using Galago.Grasshopper.Parameters;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract class VisibilitySolverComponent(string name, string nickname, string description, string icon, FovKind kind)
    : RetainedSolverComponent(name, nickname, description, icon)
{
    internal FovKind Kind { get; } = kind;
    internal SolverPlot? Plot { get; private protected set; }
    internal bool Refined { get; private set; }
    internal long AddedRays { get; private set; }
    internal string SolveState { get; private set; } = "Run is off";
    internal long ObserverCount { get; private set; }
    internal long RayCount { get; private set; }
    internal double SolveMilliseconds { get; private set; }
    internal bool HasResults { get; private set; }
    internal SolveProgress? LiveProgress { get; private set; }
    internal TimeSpan LiveElapsed { get; private set; }
    internal string? PublicationStatus { get; private set; }
    private const string LoadingResults = "Loading results";
    private GH_Document? publicationDocument;
    private bool focusRequested;
    private bool focusedThisSolution;

    protected virtual bool ShowPanel => false;

    public override void CreateAttributes()
    {
        if (ShowPanel) m_attributes = new VisibilitySolverAttributes(this);
        else base.CreateAttributes();
    }

    public override void ClearData()
    {
        Plot = null;
        HasResults = false;
        LiveProgress = null;
        FinishPublication();
        base.ClearData();
    }

    protected override void BeforeSolveInstance()
    {
        base.BeforeSolveInstance();
        SolveState = "Waiting for input";
        Plot = null;
        ObserverCount = 0;
        RayCount = 0;
        SolveMilliseconds = 0;
        HasResults = false;
        Refined = false;
        AddedRays = 0;
        LiveProgress = null;
        LiveElapsed = TimeSpan.Zero;
        FinishPublication();
        focusedThisSolution = false;
    }

    protected sealed override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddParameter(new ResultsParameter(), "Results", "Results",
            "Connect to Result Geometry, Result Metrics, or Inspect Results.", GH_ParamAccess.item);

        p.AddTextParameter("Folder", "Folder", "Saved dataset directory. Connect to Read JSON to rebuild the scene or Open Directory to browse. Empty for unsaved runs.", GH_ParamAccess.item);
    }

    protected static void RegisterOptionsAndRun(GH_InputParamManager p, int optionsIndex)
    {
        p.AddParameter(new SolverOptionsParameter(), "Options", "Solver Opts", "Optional shared Solver Options.", GH_ParamAccess.item);
        p[optionsIndex].Optional = true;
        p.AddBooleanParameter("Run", "Run", "Set true to run the solver.", GH_ParamAccess.item, false);
    }

    protected bool TryReadOptionsAndRun(IGH_DataAccess da, int optionsIndex, out SolverOptions options)
    {
        options = SolverOptions.Default;
        focusRequested = false;
        var previous = PublishPrevious(da);
        var run = false;
        da.GetData(optionsIndex + 1, ref run);
        if (!run)
        {
            if (previous is not null)
            {
                HasResults = true;
                SolveState = "Last result";
                ObserverCount += previous.Count;
                RayCount += previous.Results.Sum(result => (long)result.RayCount);
            }
            else if (!HasResults) SolveState = "Run is off";
            return false;
        }
        SolverOptionsGoo? supplied = null;
        if (da.GetData(optionsIndex, ref supplied) && supplied?.Value is { } settings)
        {
            options = settings;
            focusRequested = supplied.FocusOnRun;
            return true;
        }

        if (Params.Input[optionsIndex].SourceCount == 0)
            return true;

        AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a valid Solver Options output.");
        return false;
    }

    protected void SolveScene(IGH_DataAccess da, GalagoEnvironment environment, SolverOptions options, string? quickPath = null)
    {
        if (!HasResults) SolveState = "Computing";
        LiveProgress = null;
        PublicationStatus = null;
        var canvas = ActiveCanvas();
        var reportProgress = ShowPanel && canvas is not null;
        long start = Stopwatch.GetTimestamp();
        long lastPaint = start;
        double? solveMilliseconds = null;
        IsovistResultSet? results = null;
        Exception? failure = null;
        try
        {
            FocusBeforeSolve();
            start = lastPaint = Stopwatch.GetTimestamp();
            results = new IsovistSolver(environment, options, reportProgress ? UpdateProgress : null).ResultSet;
            solveMilliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (reportProgress)
                PaintPublication(LoadingResults);
            if (ShowPanel)
            {
                SolveMilliseconds += solveMilliseconds.Value;
                ObserverCount += results.Count;
                RayCount += results.Results.Sum(result => (long)result.RayCount);
                HasResults = true;
                if (Kind != FovKind.TwoDimensional && Plot is null && results.Results.FirstOrDefault(r =>
                        r.RayCount > 0 && r.Status is "valid_1d" or "valid_2d" or "valid_3d") is { } sample)
                    Plot = new SolverPlot(sample);
                if (Kind == FovKind.TwoDimensional && options.RefineBoundary)
                {
                    Refined = true;
                    AddedRays += results.Results.Sum(result => (long)result.RefinementRayCount);
                }
                if (SolveState is not ("Review results" or "Solve failed"))
                {
                    SolveState = results.Status switch
                    {
                        "valid" => "Solved",
                        "empty" => "No observers solved",
                        _ => "Review results"
                    };
                }
            }

            foreach (var warning in results.Warnings.Distinct())
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
            if (results.Count == 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No valid observers to solve.");
            PublishResult(da, results);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            failure = error;
            SolveState = "Solve failed";
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error,
                SimulationLog.IsSevere(error) ? $"Severe error: {error.Message}" : error.Message);
        }
        finally
        {
            var successful = failure is null && results is not null;
            var saving = reportProgress && successful && !string.IsNullOrWhiteSpace(environment.ScenePath ?? quickPath);
            if (saving)
                PaintPublication("Saving results");
            LogRun(da, environment, options, successful ? results : null,
                solveMilliseconds ?? Stopwatch.GetElapsedTime(start).TotalMilliseconds, failure, quickPath);
            RunToggleComponent.ResetAfterSolution(Params.Input.Single(port => port.Name == "Run"));

            LiveProgress = null;
            if (reportProgress && successful && OnPingDocument() is { } document)
            {
                if (saving)
                    PaintPublication(LoadingResults);
                if (publicationDocument is null)
                {
                    publicationDocument = document;
                    document.SolutionEnd += OnPublicationFinished;
                }
            }
            else
            {
                PublicationStatus = null;
                if (reportProgress) canvas!.Invalidate();
            }
        }

        void UpdateProgress(SolveProgress progress)
        {
            var now = Stopwatch.GetTimestamp();
            if (Stopwatch.GetElapsedTime(lastPaint, now) < TimeSpan.FromMilliseconds(250))
                return;

            lastPaint = now;
            LiveElapsed = Stopwatch.GetElapsedTime(start, now);
            LiveProgress = progress;
            // Paint without pumping messages or starting a nested Grasshopper solution.
            canvas!.Refresh();
        }

        void PaintPublication(string status)
        {
            PublicationStatus = status;
            LiveElapsed = Stopwatch.GetElapsedTime(start);
            canvas!.Refresh();
        }
    }

    private GH_Canvas? ActiveCanvas()
    {
        var document = OnPingDocument();
        var canvas = document is null ? null : global::Grasshopper.Instances.ActiveCanvas;
        return canvas is { Visible: true, IsDisposed: false } && ReferenceEquals(canvas.Document, document) ? canvas : null;
    }

    protected void FocusBeforeSolve()
    {
        if (!focusRequested || focusedThisSolution || ActiveCanvas() is not { } canvas)
            return;

        Attributes.PerformLayout();
        var bounds = Attributes.Bounds;
        if (bounds.IsEmpty || canvas.ClientSize.Width <= 0 || canvas.ClientSize.Height <= 0)
            return;

        var zoom = Math.Min(canvas.ClientSize.Width / (bounds.Width + 120),
            canvas.ClientSize.Height / (bounds.Height + 120));
        var viewport = canvas.Viewport;
        viewport.Zoom = Math.Min(1.5f, zoom);
        viewport.MidPoint = new System.Drawing.PointF(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        viewport.ComputeProjection();
        focusedThisSolution = true;
        canvas.Refresh();
    }

    private void OnPublicationFinished(object sender, GH_SolutionEventArgs args)
    {
        FinishPublication();
        ActiveCanvas()?.Invalidate();
    }

    private void FinishPublication()
    {
        if (publicationDocument is { } document)
            document.SolutionEnd -= OnPublicationFinished;
        publicationDocument = null;
        PublicationStatus = null;
    }

    protected void LogRun(IGH_DataAccess da, GalagoEnvironment environment, SolverOptions options,
        IsovistResultSet? results, double milliseconds, Exception? failure, string? quickPath = null)
    {
        var root = environment.ScenePath ?? quickPath;
        if (string.IsNullOrWhiteSpace(root)) return;
        try
        {
            var solver = Kind switch
            {
                FovKind.OneDimensional => "Line of Sight",
                FovKind.TwoDimensional => "Isovist 2D",
                _ => "Isovist 3D"
            };
            if (this is CompactSolverComponent) solver = "Quick " + solver;
            var folder = CreateResultFolder(root, solver, da.Iteration);
            var problem = SimulationLog.Append(folder, environment, solver, options, results, milliseconds, failure);
            if (problem is not null) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, problem);
            if (results is null) return;
            ResultFiles.Save(folder, environment, solver, options, results);
            PublishSavedFolder(da, folder);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Cannot save solver files. {ex.Message}");
        }
    }
}
