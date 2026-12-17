using Galago.Core.Environment;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class SceneOptionsComponent()
    : GalagoComponent("Scene Options", "SceneOptions", "Validate point and grid eyes before solving. Obstacle clearance warns for standalone points and filters grid samples. Contact still stops standalone points.", "3 Solve", "param_scene.png")
{
    public override Guid ComponentGuid => new("5D2951E3-B757-4DDB-8B27-465FE89B53F3");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddNumberParameter("Obstacle Clearance", "Obst. Gap", "Exclude grid eyes closer than this 3D distance to an obstacle surface, in model units. Warn for standalone eyes. Zero retains the contact check.", GH_ParamAccess.item, 0.0);
        p.AddNumberParameter("Boundary Clearance", "Edge Gap", "Minimum distance to the grid boundary at eye level in model units. Zero keeps edge samples.", GH_ParamAccess.item, 0.0);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new SceneOptionsParameter(), "Scene Options", "Scene Opts", "Connect to Scene Options on Visibility Scene.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        double obstacle = 0, boundary = 0;
        if (!da.GetData(0, ref obstacle) || !da.GetData(1, ref boundary)) return;
        try { da.SetData(0, new SceneOptionsGoo(new SceneOptions(obstacle, boundary))); }
        catch (ArgumentException error) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message); }
    }
}
