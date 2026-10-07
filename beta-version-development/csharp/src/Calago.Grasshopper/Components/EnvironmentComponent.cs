using Calago.Core.Environment;
using Calago.Core.Obstacles;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class EnvironmentComponent()
    : CalagoComponent("Environment", "Env", "Group observers and obstacles.", "Setup")
{
    public override Guid ComponentGuid => new("71E1567E-72A8-4349-B3E8-36B931308E52");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Observers", "O", "Point or grid observers.", GH_ParamAccess.list);
        pManager.AddGenericParameter("Obstacles", "B", "Obstacle objects.", GH_ParamAccess.list);
        pManager.AddTextParameter("Environment Id", "ID", "Optional environment id.", GH_ParamAccess.item, "");
        pManager.AddNumberParameter("Grid Clearance", "C", "Grid observer clearance.", GH_ParamAccess.item, 0.0);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Environment", "E", "Environment object.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var observerObjects = new List<object>();
        var obstacleObjects = new List<object>();
        var environmentId = "";
        var clearance = 0.0;
        da.GetDataList(0, observerObjects);
        da.GetDataList(1, obstacleObjects);
        da.GetData(2, ref environmentId);
        da.GetData(3, ref clearance);

        var obstacles = obstacleObjects.OfType<Obstacle>().ToList();
        var environment = new CalagoEnvironment(observerObjects, obstacles, string.IsNullOrWhiteSpace(environmentId) ? null : environmentId, clearance);
        da.SetData(0, environment);
    }
}
