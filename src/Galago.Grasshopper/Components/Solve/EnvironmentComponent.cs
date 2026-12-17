using Galago.Grasshopper.Parameters;
using Galago.Grasshopper.Scenes;
using Rhino;
using Galago.Core.Environment;
using Galago.Core.Observers;
using Galago.Core.Obstacles;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class EnvironmentComponent()
    : GalagoComponent("Visibility Scene", "Scene", "Validate observer eyes against obstacles. Invalid points stop the scene. Blocked grid samples are excluded. Contact tolerance is 0.001 model units.", "3 Solve", "environment.png")
{
    public override Guid ComponentGuid => new("71E1567E-72A8-4349-B3E8-36B931308E52");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Observer Sources", "Observers", "Connect Point Observer, Grid Observer, Path Observer or Surface Observer outputs.", GH_ParamAccess.list);
        pManager.AddParameter(new ObstacleParameter(), "Obstacles", "Obstacles", "Building, tree, or other obstacle objects that block visibility.", GH_ParamAccess.list);
        pManager[1].Optional = true;
        pManager.AddTextParameter("Scene Name", "Name", "Name of the scene and its subfolder. Defaults to Unknown.", GH_ParamAccess.item, "Unknown");
        pManager.AddTextParameter("Path", "Path", "Parent folder. Defaults to Documents/Galago on this computer.", GH_ParamAccess.item, "");
        pManager.AddBooleanParameter("Write", "Write", "Set True to build the Scene and update scene.json on every recompute. False disables the Scene output.", GH_ParamAccess.item, false);
        pManager.AddParameter(new SceneOptionsParameter(), "Scene Options", "Scene Opts", "Optional observer clearances from Scene Options. Both default to zero.", GH_ParamAccess.item);
        pManager[5].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddParameter(new SceneParameter(), "Scene", "Scene", "Visibility scene containing observer objects and typed obstacles. Connect to a visibility solver or Preview.", GH_ParamAccess.item);
        pManager.AddTextParameter("Folder", "Folder", "Full path of the folder containing the saved scene.json. Connect to Open Directory.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var write = false;
        if (!da.GetData(4, ref write) || !write)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Set Write to True to build and save the scene.");
            return;
        }

        SceneOptionsGoo? settings = null;
        if (Params.Input[5].SourceCount > 0 && (!da.GetData(5, ref settings) || settings?.Value is null))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect valid Scene Options or disconnect the input.");
            return;
        }

        var observerObjects = new List<object>();
        var obstacleObjects = new List<object>();
        var sceneName = "Unknown";
        var path = "";
        da.GetDataList(0, observerObjects);
        da.GetDataList(1, obstacleObjects);
        da.GetData(2, ref sceneName);
        da.GetData(3, ref path);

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
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Point Observer, Grid Observer, Path Observer or Surface Observer output.");

        var skippedObstacles = obstacleObjects.Count - obstacles.Count;
        if (skippedObstacles > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Some obstacle inputs were ignored. Use Building Obstacle or Tree Obstacle components.");

        if (skippedObservers > 0)
            return;

        try
        {
            var scene = new GalagoEnvironment(observers, obstacles, sceneName, settings?.Value);
            foreach (var warning in scene.ClearanceWarnings)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
            if (scene.Observers.Count == 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    $"No valid observers remain. Excluded grid samples: {scene.ExcludedObserverIds.Count}.");
            else if (scene.ExcludedObserverIds.Count > 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark,
                    $"Excluded {scene.ExcludedObserverIds.Count} grid samples by contact or clearance. See Inspect Observers.");
            da.SetData(0, new SceneGoo(scene));
            if (skippedObstacles > 0 || scene.Observers.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Skipped writing an incomplete or empty scene.");
                return;
            }
            try
            {
                SceneFiles.Write(scene, path, RhinoDoc.ActiveDoc.ModelUnitSystem.ToString());
                da.SetData(1, scene.ScenePath);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Cannot write scene. {error.Message}");
            }
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }

    private static bool IsObserverSource(object? value)
    {
        return value is ICellObserverSource or IObserver;
    }
}
