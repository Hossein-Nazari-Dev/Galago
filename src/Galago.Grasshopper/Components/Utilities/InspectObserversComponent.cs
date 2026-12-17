using Galago.Core.Environment;
using Galago.Core.Observers;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class InspectObserversComponent()
    : GalagoComponent("Inspect Observers", "CheckObservers", "Inspect observer IDs, eye points and sampling before solving. Shows stored exclusions for a validated scene.", "Utilities", "point_observer.png")
{
    public override Guid ComponentGuid => new("37B01F34-2B20-4648-8D63-145F514CE6CF");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddGenericParameter("Observers or Scene", "Source", "One observer source or Visibility Scene object.", GH_ParamAccess.item);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddTextParameter("Summary", "Summary", "Input counts and grid spacing where available. Connect to a Panel.", GH_ParamAccess.list);
        p.AddTextParameter("Observer IDs", "Obs. IDs", "IDs in input order; all per-observer outputs use this order.", GH_ParamAccess.list);
        p.AddPointParameter("Eye Points", "Eyes", "Observation points after Eye Offset Z. Scene uses these points for obstacle checks and ray origins.", GH_ParamAccess.list);
        p.AddIntegerParameter("Ray Counts", "Ray Count", "Requested directions per observer; zero indicates no field of view.", GH_ParamAccess.list);
        p.AddNumberParameter("View Depth", "Depth", "Maximum ray distance in model units; null means no field of view.", GH_ParamAccess.list);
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
            case GalagoEnvironment scene:
                observers = scene.Observers;
                summary.Add($"Excluded grid samples: {scene.ExcludedObserverIds.Count}");
                foreach (var group in scene.Exclusions.Values.GroupBy(reason => reason))
                    summary.Add($"{group.Key}: {group.Count()}");
                if (scene.ExcludedObserverIds.Count > 0)
                    summary.Add($"Excluded IDs: {string.Join(", ", scene.ExcludedObserverIds.Order(StringComparer.Ordinal))}");
                summary.Add($"Scene: {scene.SceneName}; obstacles: {scene.Obstacles.Count}");
                break;
            case GridObserver grid:
                observers = grid.Observers;
                summary.Add($"Grid: {grid.GridId}; cells: {grid.Cells.Count}");
                summary.Add($"Actual grid spacing: X={grid.ActualSpacingX:G6}, Y={grid.ActualSpacingY:G6} model units");
                break;
            case PathObserver path:
                observers = path.Observers;
                summary.Add($"Path: {path.GridId}; stations: {path.Cells.Count}");
                break;
            case SurfaceObserver surface:
                observers = surface.Observers;
                summary.Add($"Surface: {surface.GridId}; mesh faces: {surface.Cells.Count}");
                break;
            case IObserver observer:
                observers = new[] { observer };
                break;
            default:
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect an observer source or Visibility Scene output.");
                return;
        }
        summary.Add($"Observers: {observers.Count}");
        summary.Add($"Total planned rays: {observers.Sum(o => (long)(o.SampledFov?.Directions.Count ?? 0))}");
        var warnings = observers.Where(o => o.Fov is null).Select(o => $"Observer {o.ObserverId}: no field of view.").ToList();
        foreach (var group in observers.GroupBy(o => o.ObserverId).Where(g => g.Count() > 1))
            warnings.Add($"Duplicate observer ID: {group.Key}");
        if (observers.Count == 0) warnings.Add("No observers in this input.");
        foreach (var warning in warnings.Distinct())
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);
        da.SetDataList(0, summary);
        da.SetDataList(1, observers.Select(o => o.ObserverId));
        da.SetDataList(2, observers.Select(o => o.Eye));
        da.SetDataList(3, observers.Select(o => o.SampledFov?.Directions.Count ?? 0));
        da.SetDataList(4, observers.Select(o => o.Fov?.Depth));
    }
}
