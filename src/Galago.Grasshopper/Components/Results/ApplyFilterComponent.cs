using Galago.Core.Results;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Components;

public sealed class ApplyFilterComponent()
    : GalagoComponent("Apply Filter", "Filter", "Build a filter shared by Result Geometry and Result Metrics.", "4 Results", "param_results.png")
{
    public override Guid ComponentGuid => new("B0EB4E8D-2AEA-4229-853C-63F89CAB767A");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddTextParameter("Hit Classes", "Classes", "Optional hit classes: Opaque, Transparent or Plant. Empty includes all classes.", GH_ParamAccess.list);
        p.AddTextParameter("Obstacle IDs", "Obst. IDs", "Optional exact obstacle IDs. Empty includes all obstacles.", GH_ParamAccess.list);
        p.AddTextParameter("Observer IDs", "Obs. IDs", "Optional exact observer IDs. Empty includes all observers.", GH_ParamAccess.list);
        p[0].Optional = p[1].Optional = p[2].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new ResultFilterParameter(), "Filter", "Filter", "Connect to Filter on Result Geometry and Result Metrics.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var classes = new List<string>();
        var obstacles = new List<string>();
        var observers = new List<string>();
        da.GetDataList(0, classes);
        da.GetDataList(1, obstacles);
        da.GetDataList(2, observers);
        HitClass mask = 0;
        foreach (var name in classes.Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            var parsed = name.Trim().ToLowerInvariant() switch
            {
                "opaque" => HitClass.Opaque,
                "transparent" => HitClass.Transparent,
                "plant" => HitClass.Plant,
                _ => (HitClass)0
            };
            if (parsed == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Unknown hit class '{name}'. Use Opaque, Transparent or Plant.");
                return;
            }
            mask |= parsed;
        }
        da.SetData(0, new ResultFilterGoo(new ResultFilter(mask, obstacles, observers)));
    }

    internal static bool TryReadFilter(GH_Component component, IGH_DataAccess da, int index, IsovistResultSet results, out ResultFilter? filter)
    {
        filter = null;
        if (component.Params.Input[index].SourceCount == 0) return true;
        ResultFilterGoo? goo = null;
        if (!da.GetData(index, ref goo) || goo?.Value is not { } settings)
        {
            component.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a valid Filter from Apply Filter.");
            return false;
        }
        if (results.Graph is not null && settings.FiltersContacts)
        {
            component.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Visibility Graph results support Observer IDs only.");
            return false;
        }
        filter = settings;
        return true;
    }
}
