using Calago.Core.Environment;
using Calago.Core.Observers;
using Calago.Core.Obstacles;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class EnvironmentComponent()
    : CalagoComponent("Visibility Scene", "Scene", "Group observer sources and obstacles into one solve-ready scene.", "Solve", "environment.png")
{
    public override Guid ComponentGuid => new("71E1567E-72A8-4349-B3E8-36B931308E52");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Observers", "O", "Point Observer and/or Observer Grid objects to solve.", GH_ParamAccess.list);
        pManager.AddGenericParameter("Obstacles", "B", "Building, tree, or other obstacle objects that block visibility.", GH_ParamAccess.list);
        pManager[1].Optional = true;
        pManager.AddTextParameter("Scene ID", "ID", "Optional stable id for this analysis environment.", GH_ParamAccess.item, "");
        pManager.AddNumberParameter("Grid Clearance (Unavailable)", "Clearance", "Reserved input: only zero is supported by this C# beta. Surface contact is handled by solver tolerance.", GH_ParamAccess.item, 0.0);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Scene", "Scene", "Visibility scene containing observer objects and typed obstacles. Connect to a visibility solver.", GH_ParamAccess.item);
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

        if (clearance != 0)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Grid clearance is not implemented in this C# beta. Set it to zero.");
            return;
        }

        var observers = observerObjects
            .Select(GrasshopperValue.Unwrap)
            .Where(IsObserverSource)
            .Select(value => value!)
            .ToList();
        var obstacles = obstacleObjects
            .Select(GrasshopperValue.Unwrap)
            .OfType<Obstacle>()
            .ToList();

        var skippedObservers = observerObjects.Count - observers.Count;
        if (skippedObservers > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Observers input only accepts Point Observer or Observer Grid objects.");

        var skippedObstacles = obstacleObjects.Count - obstacles.Count;
        if (skippedObstacles > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Some obstacle inputs were ignored. Use Building Obstacle or Tree Obstacle components.");

        if (skippedObservers > 0)
            return;

        var environment = new CalagoEnvironment(observers, obstacles, string.IsNullOrWhiteSpace(environmentId) ? null : environmentId, clearance);
        da.SetData(0, environment);
    }

    private static bool IsObserverSource(object? value)
    {
        return value is GridObserver or IObserver;
    }
}
