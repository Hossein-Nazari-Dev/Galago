using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract class SceneSolverComponent(string name, string nickname, string description, string icon,
    FovKind kind) : VisibilitySolverComponent(name, nickname, description, icon, kind)
{
    protected sealed override bool ShowPanel => true;
    protected sealed override int RunInputIndex => 2;

    protected sealed override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect Scene. Run saves results under the scene folder when available.", GH_ParamAccess.item);
        p[0].Optional = true;
        RegisterOptionsAndRun(p, 1);
    }

    protected sealed override string SolveRun(IGH_DataAccess da, ref Guid runId)
    {
        SceneGoo? scene = null;
        da.GetData(0, ref scene);
        if (scene?.Value is not GalagoEnvironment environment)
            throw new ArgumentException("Connect a Galago Scene.");

        if (Kind == FovKind.TwoDimensional)
            Plot = new SolverPlot(environment.ObserverSources, Plot);
        var options = ReadOptions(da, 1, out var supplied);

        if (environment.Observers.Any(observer => observer.Fov?.Kind != Kind))
        {
            var failure = new ArgumentException($"{Name} requires observers sampled for this visibility family.");
            LogRun(da, runId, environment, options, null, 0, failure);
            throw failure;
        }

        return RunWithPanel(da, ref runId, environment, options, supplied?.Interactive ?? true);
    }
}
