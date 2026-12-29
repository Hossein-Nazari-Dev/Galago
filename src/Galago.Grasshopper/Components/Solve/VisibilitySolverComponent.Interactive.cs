using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Galago.Core.Environment;
using Galago.Core.Results;
using Galago.Core.Solvers;
using Grasshopper.Kernel;
using Timer = System.Windows.Forms.Timer;

namespace Galago.Grasshopper.Components;

public abstract partial class VisibilitySolverComponent
{
    private static readonly TimeSpan BatchBudget = TimeSpan.FromMilliseconds(30);
    private readonly Queue<PendingSolve> pending = new();
    private Dictionary<int, FinishedRun> finished = [];
    private Dictionary<int, FinishedRun>? publishing;
    private Timer? timer;

    private protected string RunWithPanel(IGH_DataAccess da, ref Guid runId, GalagoEnvironment scene,
        SolverOptions options, bool interactive, bool directed = false, double? viewDepth = null)
    {
        var iteration = da.Iteration;
        var graph = Kind is null;
        var request = new SolveRequest(scene, options.IntersectionTolerance, options.RefineBoundary,
            options.ChordError, options.AngularThreshold, interactive, directed, viewDepth);
        if (publishing?.TryGetValue(iteration, out var completed) == true && completed.Request == request)
        {
            runId = completed.RunId;
            return SolveScene(da, runId, scene, options, prepared: completed.Solve);
        }

        var currentId = runId;
        if (!interactive || ActiveCanvas() is not { InvokeRequired: false })
        {
            return SolveScene(da, currentId, scene, options,
                solveGraph: graph
                    ? progress => VisibilityGraphSolver.Solve(scene, directed, viewDepth, options.IntersectionTolerance, progress)
                    : null,
                remember: solve => finished[iteration] = new FinishedRun(request, currentId, solve));
        }

        FocusBeforeSolve();
        var nodes = scene.Observers.Count;
        var preparing = new SolveProgress(SolveStage.Preparing, 0, nodes, 0, 0)
            { TotalPairs = graph ? (long)nodes * (nodes - 1) / 2 : 0 };
        var job = new PendingSolve(iteration, request, currentId, preparing, complete => graph
            ? VisibilityGraphSolver.SolveSteps(scene, directed, viewDepth, options.IntersectionTolerance, complete)
            : IsovistSolver.SolveSteps(scene, options, complete));
        pending.Enqueue(job);
        if (pending.Count == 1) ShowDeferredProgress(job.Progress, TimeSpan.Zero, TimeSpan.Zero);
        return "Running";
    }

    private void StartPendingSolves()
    {
        if (pending.Count == 0)
        {
            finished.Clear();
            return;
        }
        if (timer is not null) return;
        timer = new Timer { Interval = 15 };
        timer.Tick += AdvanceJobs;
        timer.Start();
    }

    private void AdvanceJobs(object? sender, EventArgs args)
    {
        if (Locked || OnPingDocument() is not { } document)
        {
            CancelJobs();
            return;
        }
        if (!document.Enabled || !GH_Document.EnableSolutions || document.SolutionDepth != 0) return;

        // Rhino geometry stays on the host thread. Let the message loop run between batches.
        var start = Stopwatch.GetTimestamp();
        while (pending.TryPeek(out var job))
        {
            if (!job.Advance())
            {
                finished[job.Iteration] = job.Finish();
                pending.Dequeue().Dispose();
            }
            if (Stopwatch.GetElapsedTime(start) >= BatchBudget && pending.TryPeek(out var active))
            {
                ShowDeferredProgress(active.Progress, active.Elapsed, active.PairElapsed);
                return;
            }
        }

        StopTimer();
        // Publish once through Grasshopper, which rechecks Run and the current input values.
        publishing = finished;
        finished = [];
        try { ExpireSolution(true); }
        finally { publishing = null; }
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        CancelJobs();
        base.RemovedFromDocument(document);
    }

    public override void DocumentContextChanged(GH_Document document, GH_DocumentContext context)
    {
        if (context == GH_DocumentContext.Close) CancelJobs();
        base.DocumentContextChanged(document, context);
    }

    private void CancelJobs()
    {
        StopTimer();
        while (pending.TryDequeue(out var job)) job.Dispose();
        finished.Clear();
    }

    private void StopTimer()
    {
        timer?.Dispose();
        timer = null;
    }

    private sealed record SolveRequest(GalagoEnvironment Scene, double Tolerance, bool Refine, double ChordError,
        double AngularThreshold, bool Interactive, bool Directed, double? ViewDepth);

    private sealed record FinishedRun(SolveRequest Request, Guid RunId, SolveCompletion Solve);

    private sealed class PendingSolve : IDisposable
    {
        private readonly SolveRequest request;
        private readonly Guid runId;
        private readonly IEnumerator<SolveProgress> steps;
        private IsovistResultSet? result;
        private ExceptionDispatchInfo? failure;
        private long? start;
        private long? pairStart;

        internal PendingSolve(int iteration, SolveRequest request, Guid runId,
            SolveProgress preparing, Func<Action<IsovistResultSet>, IEnumerable<SolveProgress>> startSteps)
        {
            Iteration = iteration;
            this.request = request;
            this.runId = runId;
            Progress = preparing;
            steps = startSteps(value => result = value).GetEnumerator();
        }

        internal int Iteration { get; }
        internal SolveProgress Progress { get; private set; }
        internal TimeSpan Elapsed => start is long value ? Stopwatch.GetElapsedTime(value) : TimeSpan.Zero;
        internal TimeSpan PairElapsed => pairStart is long value ? Stopwatch.GetElapsedTime(value) : TimeSpan.Zero;

        internal bool Advance()
        {
            start ??= Stopwatch.GetTimestamp();
            try
            {
                if (!steps.MoveNext()) return false;
                Progress = steps.Current;
                if (Progress.Stage == SolveStage.CheckingPairs) pairStart ??= Stopwatch.GetTimestamp();
                return true;
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                failure = ExceptionDispatchInfo.Capture(error);
                return false;
            }
        }

        internal FinishedRun Finish() => new(request, runId, new SolveCompletion(result, failure, Elapsed.TotalMilliseconds));

        public void Dispose() => steps.Dispose();
    }
}
