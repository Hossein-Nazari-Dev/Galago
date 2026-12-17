using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public abstract class SceneSolverComponent(string name, string nickname, string description, string icon,
    FovKind kind) : VisibilitySolverComponent(name, nickname, description, icon, kind)
{
    protected sealed override bool ShowPanel => true;

    protected sealed override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect Visibility Scene. Run saves results under the scene folder when available.", GH_ParamAccess.item);
        RegisterOptionsAndRun(p, 1);
    }

    protected sealed override void SolveInstance(IGH_DataAccess da)
    {
        SceneGoo? scene = null;
        da.GetData(0, ref scene);
        if (Kind == FovKind.TwoDimensional && scene?.Value is GalagoEnvironment input)
            Plot = new SolverPlot(input.ObserverSources, Plot);

        if (!TryReadOptionsAndRun(da, 1, out var options))
            return;

        if (scene?.Value is not GalagoEnvironment environment)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Galago Visibility Scene.");
            return;
        }

        if (environment.Observers.Any(observer => observer.Fov?.Kind != Kind))
        {
            var message = $"{Name} requires observers sampled for this visibility family.";
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, message);
            LogRun(da, environment, options, null, 0, new ArgumentException(message));
            return;
        }

        SolveScene(da, environment, options);
    }
}
