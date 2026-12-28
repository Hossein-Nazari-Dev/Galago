using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Galago.Core.Environment;
using Galago.Core.Results;
using Galago.Core.Solvers;
using Grasshopper.Kernel;
using Timer = System.Windows.Forms.Timer;

namespace Galago.Grasshopper.Components;

public sealed partial class VisibilityGraphComponent
{
    private static readonly TimeSpan BatchBudget = TimeSpan.FromMilliseconds(30);
    private readonly Queue<GraphJob> pending = new();
    private Dictionary<int, FinishedGraph> finished = [];
    private Dictionary<int, FinishedGraph>? publishing;
    private Timer? timer;

    private string RunGraph(IGH_DataAccess da, ref Guid runId, GraphRequest request)
    {
        var iteration = da.Iteration;
        var options = new SolverOptions(intersectionTolerance: request.Tolerance);
        if (publishing?.TryGetValue(iteration, out var completed) == true && completed.Request == request)
        {
            runId = completed.RunId;
            return SolveScene(da, runId, request.Scene, options, prepared: completed.Solve);
        }

        var currentId = runId;
        if (!request.Interactive || ActiveCanvas() is not { InvokeRequired: false })
        {
            return SolveScene(da, currentId, request.Scene, options,
                solveGraph: progress => VisibilityGraphSolver.Solve(
                    request.Scene, request.Directed, request.Depth, request.Tolerance, progress),
                remember: solve => finished[iteration] = new FinishedGraph(request, currentId, solve));
        }

        FocusBeforeSolve();
        var job = new GraphJob(iteration, request, currentId);
        pending.Enqueue(job);
        if (pending.Count == 1) ShowDeferredProgress(job.Progress, TimeSpan.Zero, TimeSpan.Zero);
        return "Running";
    }

    protected override void AfterSolveInstance()
    {
        base.AfterSolveInstance();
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

    public override void ClearData()
    {
        if (publishing is null) CancelJobs();
        base.ClearData();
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

    private sealed record GraphRequest(GalagoEnvironment Scene, bool Directed, double? Depth, double Tolerance, bool Interactive);

    private sealed record FinishedGraph(GraphRequest Request, Guid RunId, SolveCompletion Solve);

    private sealed class GraphJob : IDisposable
    {
        private readonly GraphRequest request;
        private readonly Guid runId;
        private readonly IEnumerator<SolveProgress> steps;
        private IsovistResultSet? result;
        private ExceptionDispatchInfo? failure;
        private long? start;
        private long? pairStart;

        internal GraphJob(int iteration, GraphRequest request, Guid runId)
        {
            Iteration = iteration;
            this.request = request;
            this.runId = runId;
            var nodes = request.Scene.Observers.Count;
            Progress = new SolveProgress(SolveStage.Preparing, 0, nodes, 0, 0)
                { TotalPairs = (long)nodes * (nodes - 1) / 2 };
            steps = VisibilityGraphSolver.SolveSteps(request.Scene, request.Directed, request.Depth, request.Tolerance,
                value => result = value).GetEnumerator();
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

        internal FinishedGraph Finish() => new(request, runId, new SolveCompletion(result, failure, Elapsed.TotalMilliseconds));

        public void Dispose() => steps.Dispose();
    }
}
