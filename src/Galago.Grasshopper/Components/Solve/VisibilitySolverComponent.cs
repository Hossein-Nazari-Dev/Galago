using Galago.Core.Fov;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Galago.Core.Environment;
using Galago.Core.Solvers;
using Galago.Core.Results;
using Galago.Grasshopper.Scenes;
using Galago.Grasshopper.Parameters;
using GH_IO.Serialization;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract partial class VisibilitySolverComponent(string name, string nickname, string description, string icon, FovKind? kind)
    : GalagoComponent(name, nickname, description, "3 Solve", icon)
{
    internal FovKind? Kind { get; } = kind;
    internal SolverPlot? Plot { get; private protected set; }
    internal bool Refined { get; private set; }
    internal long AddedRays { get; private set; }
    internal string SolveState { get; private set; } = "Run is off";
    internal long ObserverCount { get; private set; }
    internal long RayCount { get; private set; }
    internal long EdgeCount { get; private set; }
    internal Guid? ResultRunId { get; private set; }
    internal double SolveMilliseconds { get; private set; }
    internal bool HasResults { get; private set; }
    internal SolveProgress? LiveProgress { get; private set; }
    internal TimeSpan LiveElapsed { get; private set; }
    internal TimeSpan LivePairElapsed { get; private set; }
    internal string? PublicationStatus { get; private set; }
    private const string LoadingResults = "Loading results";
    private GH_Document? publicationDocument;
    private bool focusRequested;
    private bool focusedThisSolution;

    protected virtual bool ShowPanel => false;
    internal bool SupportsInteractive => ShowPanel;
    protected abstract int RunInputIndex { get; }

    public override void CreateAttributes()
    {
        if (ShowPanel) m_attributes = new VisibilitySolverAttributes(this);
        else base.CreateAttributes();
    }

    public override void ClearData()
    {
        if (publishing is null) CancelJobs();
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
        EdgeCount = 0;
        ResultRunId = null;
        SolveMilliseconds = 0;
        HasResults = false;
        Refined = false;
        AddedRays = 0;
        LiveProgress = null;
        LiveElapsed = TimeSpan.Zero;
        LivePairElapsed = TimeSpan.Zero;
        FinishPublication();
        focusedThisSolution = false;
    }

    protected override void AfterSolveInstance()
    {
        base.AfterSolveInstance();
        // Keep Grasshopper's gaps for mixed iterations, but clear an entirely empty output.
        foreach (var index in new[] { 0, 1, 3 })
        {
            var output = Params.Output[index];
            if (!output.VolatileData.AllData(true).Any(value => value is { IsValid: true })) output.ClearData();
        }
        StartPendingSolves();
    }

    public override bool Read(GH_IReader reader)
    {
        var optional = Params.Input.Select(port => port.Optional).ToArray();
        if (reader is GH_IWriter writer &&
            reader.FindChunk("param_output", 1) is not null &&
            reader.FindChunk("param_output", 2) is null && reader.FindChunk("param_output", 3) is null)
        {
            // Legacy solvers stored only Results and Folder. Leave those IDs and their wires intact.
            for (var index = 2; index < Params.Output.Count; index++)
                Params.Output[index].Write(writer.CreateChunk("param_output", index));
        }
        var read = base.Read(reader);
        for (var index = 0; index < optional.Length && index < Params.Input.Count; index++)
            if (optional[index]) Params.Input[index].Optional = true;
        return read;
    }

    protected sealed override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddParameter(new ResultsParameter(), "Results", "Results",
            "Connect to Result Geometry, Result Metrics, or Inspect Results.", GH_ParamAccess.item);

        p.AddTextParameter("Folder", "Folder", "Saved dataset directory. Connect to Read JSON to rebuild the scene or Open Directory to browse. Empty for unsaved runs.", GH_ParamAccess.item);
        p.AddTextParameter("Status", "Status", "Off, Solved, Partial, or Failed. Interactive solvers also report Running. Read Results only when Solved.", GH_ParamAccess.item);
        p.AddTextParameter("Run ID", "Run ID", "Unique ID of this attempt, including unsuccessful runs. Empty when Run is off.", GH_ParamAccess.item);
    }

    protected sealed override void SolveInstance(IGH_DataAccess da)
    {
        var run = false;
        if (!da.GetData(RunInputIndex, ref run) || !run)
        {
            Message = "";
            SolveState = "Run is off";
            da.SetData(2, "Off");
            return;
        }

        var runId = Guid.NewGuid();
        try
        {
            da.SetData(2, SolveRun(da, ref runId));
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Message = "";
            SolveState = "Solve failed";
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error,
                SimulationLog.IsSevere(error) ? $"Severe error: {error.Message}" : error.Message);
            da.SetData(2, "Failed");
        }
        da.SetData(3, runId.ToString("D"));
    }

    protected abstract string SolveRun(IGH_DataAccess da, ref Guid runId);

    protected static void RegisterOptionsAndRun(GH_InputParamManager p, int optionsIndex)
    {
        p.AddParameter(new SolverOptionsParameter(), "Options", "Solver Opts", "Optional shared Solver Options.", GH_ParamAccess.item);
        p[optionsIndex].Optional = true;
        p.AddBooleanParameter("Run", "Run", "Set true to run the solver.", GH_ParamAccess.item, false);
    }

    protected SolverOptions ReadOptions(IGH_DataAccess da, int optionsIndex, out SolverOptionsGoo? supplied)
    {
        supplied = null;
        focusRequested = false;
        if (da.GetData(optionsIndex, ref supplied) && supplied?.Value is { } settings)
        {
            focusRequested = supplied.FocusOnRun;
            return settings;
        }

        if (Params.Input[optionsIndex].SourceCount == 0)
            return SolverOptions.Default;

        throw new ArgumentException("Connect a valid Solver Options output.");
    }

    private void CountResults(IsovistResultSet results)
    {
        ResultRunId = results.RunId;
        ObserverCount += results.Count;
        if (results.Graph is { } graph) EdgeCount += graph.EdgeCount;
        else RayCount += results.Results.Sum(result => (long)result.RayCount);
    }

    private protected sealed record SolveCompletion(IsovistResultSet? Results, ExceptionDispatchInfo? Failure,
        double Milliseconds, RunFiles? Files = null);

    private protected sealed record RunFiles(string? Folder, IReadOnlyList<string> Warnings);

    private protected string SolveScene(IGH_DataAccess da, Guid runId, GalagoEnvironment environment, SolverOptions options,
        string? quickPath = null, Func<Action<SolveProgress>?, IsovistResultSet>? solveGraph = null,
        SolveCompletion? prepared = null, Action<SolveCompletion>? remember = null)
    {
        if (!HasResults) SolveState = "Computing";
        LiveProgress = null;
        PublicationStatus = null;
        var canvas = ActiveCanvas();
        var reportProgress = ShowPanel && canvas is not null;
        long start = Stopwatch.GetTimestamp();
        long lastPaint = start;
        long? pairStart = null;
        double? solveMilliseconds = prepared?.Milliseconds;
        IsovistResultSet? results = null;
        Exception? failure = null;
        var completed = false;
        try
        {
            if (prepared is null) FocusBeforeSolve();
            start = lastPaint = Stopwatch.GetTimestamp();
            Action<SolveProgress>? progress = reportProgress ? UpdateProgress : null;
            prepared?.Failure?.Throw();
            results = prepared is not null
                ? prepared.Results!
                : solveGraph?.Invoke(progress) ?? new IsovistSolver(environment, options, progress).ResultSet;
            results.RunId = runId;
            solveMilliseconds ??= Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (reportProgress)
                PaintPublication(LoadingResults);
            if (ShowPanel)
            {
                SolveMilliseconds += solveMilliseconds.Value;
                CountResults(results);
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
            else if (results.Graph is { } graph)
                Message = $"{results.Count} nodes / {graph.EdgeCount} edges";

            var warnings = results.Graph is null ? results.Warnings : results.Warnings.Concat(environment.ClearanceWarnings);
            foreach (var warning in warnings.Distinct())
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
            if (results.Count == 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No valid observers to solve.");
            var status = results.Status switch
            {
                "valid" => "Solved",
                "partial" => "Partial",
                _ => "Failed"
            };
            completed = status == "Solved";
            if (completed) da.SetData(0, new ResultsGoo(results));
            return status;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            failure = error;
            throw;
        }
        finally
        {
            var saving = reportProgress && completed && prepared?.Files is null &&
                !string.IsNullOrWhiteSpace(environment.ScenePath ?? quickPath);
            if (saving)
                PaintPublication("Saving results");
            var elapsed = solveMilliseconds ?? Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var files = prepared?.Files ?? SaveRunFiles(da.Iteration, runId, environment, options, results, elapsed, failure, quickPath);
            PublishRunFiles(da, files);
            remember?.Invoke(new SolveCompletion(results, failure is null ? null : ExceptionDispatchInfo.Capture(failure), elapsed, files));

            LiveProgress = null;
            if (reportProgress && completed && OnPingDocument() is { } document)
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
            if (progress.Stage == SolveStage.CheckingPairs)
                pairStart ??= now;
            var stageChanged = LiveProgress?.Stage != progress.Stage;
            if (!stageChanged && Stopwatch.GetElapsedTime(lastPaint, now) < TimeSpan.FromMilliseconds(250))
                return;

            lastPaint = now;
            LiveElapsed = Stopwatch.GetElapsedTime(start, now);
            LivePairElapsed = pairStart is long checkingStart ? Stopwatch.GetElapsedTime(checkingStart, now) : TimeSpan.Zero;
            LiveProgress = progress;
            // Paint without pumping messages or starting a nested Grasshopper solution.
            canvas!.Refresh();
        }

        void PaintPublication(string status)
        {
            PublicationStatus = status;
            LiveElapsed = TimeSpan.FromMilliseconds(prepared?.Milliseconds ?? 0) + Stopwatch.GetElapsedTime(start);
            canvas!.Refresh();
        }
    }

    private protected void ShowDeferredProgress(SolveProgress progress, TimeSpan elapsed, TimeSpan pairElapsed)
    {
        SolveState = "Computing";
        LiveProgress = progress;
        LiveElapsed = elapsed;
        LivePairElapsed = pairElapsed;
        ActiveCanvas()?.Invalidate();
    }

    private protected GH_Canvas? ActiveCanvas()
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

    protected void LogRun(IGH_DataAccess da, Guid runId, GalagoEnvironment environment, SolverOptions options,
        IsovistResultSet? results, double milliseconds, Exception? failure, string? quickPath = null) =>
        PublishRunFiles(da, SaveRunFiles(da.Iteration, runId, environment, options, results, milliseconds, failure, quickPath));

    private RunFiles SaveRunFiles(int iteration, Guid runId, GalagoEnvironment environment, SolverOptions options,
        IsovistResultSet? results, double milliseconds, Exception? failure, string? quickPath)
    {
        var root = environment.ScenePath ?? quickPath;
        if (string.IsNullOrWhiteSpace(root)) return new RunFiles(null, []);
        var warnings = new List<string>();
        try
        {
            var solver = Name;
            if (Kind is null)
                environment.Units ??= Rhino.RhinoDoc.ActiveDoc?.ModelUnitSystem.ToString();
            var folder = ResultFiles.CreateFolder(root, $"{solver} - {InstanceGuid:N}-{iteration}");
            var problem = SimulationLog.Append(folder, environment, solver, options, results, milliseconds, failure, runId);
            if (problem is not null) warnings.Add(problem);
            if (failure is not null || results?.Status != "valid") return new RunFiles(null, warnings);
            ResultFiles.Save(folder, environment, solver, options, results);
            return new RunFiles(folder, warnings);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            warnings.Add($"Cannot save solver files. {ex.Message}");
            return new RunFiles(null, warnings);
        }
    }

    private void PublishRunFiles(IGH_DataAccess da, RunFiles files)
    {
        foreach (var warning in files.Warnings) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
        if (files.Folder is not null) da.SetData(1, files.Folder);
    }
}
