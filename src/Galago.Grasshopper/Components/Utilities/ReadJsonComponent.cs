using Galago.Grasshopper.Parameters;
using Galago.Grasshopper.Scenes;
using Grasshopper.Kernel;
using Rhino;

namespace Galago.Grasshopper.Components;

public sealed class ReadJsonComponent()
    : GalagoComponent("Read JSON", "ReadJSON", "Rebuild and validate a saved Galago scene.", "Utilities", "param_scene.png")
{
    public override Guid ComponentGuid => new("87B94437-8017-4DCF-864D-D821CAE31D18");

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddTextParameter("JSON", "JSON", "Connect Folder from Visibility Scene or a solver, a scene.json or results.json path, or scene JSON text. Recompute to reload changes.", GH_ParamAccess.item);

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new SceneParameter(), "Scene", "Scene", "Connect to Preview, Inspect Observers or a solver.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var input = "";
        if (!da.GetData(0, ref input)) return;
        try
        {
            var scene = SceneFiles.Read(input, RhinoDoc.ActiveDoc.ModelUnitSystem.ToString());
            foreach (var warning in scene.ClearanceWarnings)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
            if (scene.Observers.Count == 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Scene has no valid observers.");
            da.SetData(0, new SceneGoo(scene));
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Cannot read scene. {error.Message}");
        }
    }
}
