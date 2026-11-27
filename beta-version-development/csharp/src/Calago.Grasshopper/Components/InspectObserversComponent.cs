using Calago.Core.Environment;
using Calago.Core.Observers;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class InspectObserversComponent()
    : CalagoComponent("Inspect Observers", "CheckObservers", "Inspect observer IDs, base points, eye points and sampling before solving. Does not test obstacle intersections.", "Debug")
{
    public override Guid ComponentGuid => new("37B01F34-2B20-4648-8D63-145F514CE6CF");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddGenericParameter("Observers or Scene", "Source", "One Point Observer, Observer Grid, or Visibility Scene object.", GH_ParamAccess.item);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddTextParameter("Summary", "Report", "Input counts and grid spacing where available. Connect to a Panel.", GH_ParamAccess.list);
        p.AddTextParameter("Observer IDs", "IDs", "IDs in input order; all per-observer outputs use this order.", GH_ParamAccess.list);
        p.AddPointParameter("Base Points", "Base", "Original observer positions before the world-Z eye offset.", GH_ParamAccess.list);
        p.AddPointParameter("Eye Points", "Eyes", "Actual ray origins after the world-Z eye offset.", GH_ParamAccess.list);
        p.AddIntegerParameter("Ray Counts", "Rays", "Requested directions per observer; zero indicates no field of view.", GH_ParamAccess.list);
        p.AddNumberParameter("View Distances", "Distance", "Maximum ray distance in model units; null means no field of view.", GH_ParamAccess.list);
        p.AddTextParameter("Warnings", "Warnings", "Duplicate IDs, absent FOV and empty-input diagnostics. Containment is checked by the solver.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? input = null;
        if (!da.GetData(0, ref input)) return;
        var source = GrasshopperValue.Unwrap(input);
        var summary = new List<string>();
        IReadOnlyList<IObserver> observers;
        switch (source)
        {
            case CalagoEnvironment scene:
                observers = scene.Observers;
                summary.Add($"Scene: {scene.EnvironmentId}; obstacles: {scene.Obstacles.Count}");
                break;
            case GridObserver grid:
                observers = grid.Observers;
                summary.Add($"Grid: {grid.GridId}; cells: {grid.Cells.Count}");
                summary.Add($"Actual grid spacing: X={grid.ActualSpacingX:G6}, Y={grid.ActualSpacingY:G6} model units");
                break;
            case IObserver observer:
                observers = new[] { observer };
                break;
            default:
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Point Observer, Observer Grid, or Visibility Scene object; raw points and meshes are not accepted.");
                return;
        }
        summary.Add($"Observers: {observers.Count}");
        summary.Add($"Total planned rays: {observers.Sum(o => (long)(o.Fov?.Directions.Count ?? 0))}");
        var warnings = observers.Where(o => o.Fov is null).Select(o => $"Observer {o.ObserverId}: no field of view.").ToList();
        foreach (var group in observers.GroupBy(o => o.ObserverId).Where(g => g.Count() > 1))
            warnings.Add($"Duplicate observer ID: {group.Key}");
        if (observers.Count == 0) warnings.Add("No observers in this input.");
        if (warnings.Count > 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "See the Warnings output for diagnostics.");
        da.SetDataList(0, summary);
        da.SetDataList(1, observers.Select(o => o.ObserverId));
        da.SetDataList(2, observers.Select(o => o.Position));
        da.SetDataList(3, observers.Select(o => o.Eye));
        da.SetDataList(4, observers.Select(o => o.Fov?.Directions.Count ?? 0));
        da.SetDataList(5, observers.Select(o => o.Fov?.Depth));
        da.SetDataList(6, warnings);
    }
}
