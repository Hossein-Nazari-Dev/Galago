using Galago.Grasshopper.Parameters;
using Galago.Core.Results;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class InspectResultsComponent()
    : GalagoComponent("Inspect Results", "CheckResults", "Inspect stored solve status and exclusions without rerunning visibility. A valid solve status is not a geometric accuracy certificate.", "Utilities", "inspect_results.png")
{
    public override Guid ComponentGuid => new("B8D83DB0-A714-4A90-82A6-5575865011D0");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new ResultsParameter(), "Results", "Results", "Stored results from any Galago solver.", GH_ParamAccess.item);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddTextParameter("Summary", "Summary", "Run ID, counts and recorded overall status. Connect to a Panel.", GH_ParamAccess.list);
        p.AddTextParameter("Observer IDs", "Obs. IDs", "Solved observer IDs, aligned with statuses and counts below.", GH_ParamAccess.list);
        p.AddTextParameter("Observer Statuses", "Status", "Recorded status for each solved observer.", GH_ParamAccess.list);
        p.AddIntegerParameter("Ray Counts", "Ray Count", "Ray count per solved observer.", GH_ParamAccess.list);
        p.AddIntegerParameter("Obstacle Hit Counts", "Hit Counts", "Hit count per solved observer; zero hits can be valid free space.", GH_ParamAccess.list);
        p.AddTextParameter("Excluded Observer IDs", "Excluded IDs", "Observers skipped by the solver. They have no result row.", GH_ParamAccess.list);
        p.AddTextParameter("Invalid Observer IDs", "Invalid IDs", "Solved observers without a valid visibility result.", GH_ParamAccess.list);
        p.AddPointParameter("Invalid Points", "Invalid Eyes", "Eye positions in Invalid Observer IDs order.", GH_ParamAccess.list);
        p.AddPointParameter("Excluded Points", "Excluded Eyes", "Filtered grid eyes in Excluded Observer IDs order.", GH_ParamAccess.list);
        p.AddLineParameter("Invalid Rays", "Invalid Rays", "Stored rays per invalid observer, indexed by Invalid Observer IDs.", GH_ParamAccess.tree);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? input = null;
        if (!da.GetData(0, ref input) || GrasshopperValue.Unwrap(input) is not IsovistResultSet set)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from a Galago solver.");
            return;
        }

        var invalid = set.Results.Where(r => r.Status is not ("valid_1d" or "valid_2d" or "valid_3d" or "valid_graph")).ToList();
        var warnings = set.Warnings.Concat(set.Results.SelectMany(r => r.Warnings)).Distinct().ToList();
        var duplicates = set.ObserverIds.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
            warnings.Add($"Duplicate observer IDs: {string.Join(", ", duplicates)}. Metric lookup requires unique IDs.");
        if (set.Count == 0)
            warnings.Add("No solved observers. Check scene inputs and excluded observer IDs.");
        foreach (var warning in warnings)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, warning);

        da.SetDataList(0, new[]
        {
            $"Status: {set.Status}",
            $"Solved observers: {set.Count}",
            $"Excluded observers: {set.ExcludedObserverIds.Count}",
            $"Invalid results: {invalid.Count}",
            $"Total rays: {set.Results.Sum(r => (long)r.RayCount)}",
            "Stored status only; geometric accuracy has not been revalidated.",
            $"Run ID: {set.RunId?.ToString("D") ?? "unavailable"}"
        });
        da.SetDataList(1, set.ObserverIds);
        da.SetDataList(2, set.Statuses);
        da.SetDataList(3, set.Results.Select(r => r.RayCount));
        da.SetDataList(4, set.Results.Select(r => r.HitCount));
        var excluded = set.ExcludedObserverIds.OrderBy(id => id, StringComparer.Ordinal).ToList();
        da.SetDataList(5, excluded);
        da.SetDataList(6, invalid.Select(r => r.ObserverId));
        da.SetDataList(7, invalid.Select(r => r.Eye));
        da.SetDataList(8, excluded.Select(id => set.ExcludedEyes.TryGetValue(id, out var eye) ? new GH_Point(eye) : null));
        var rays = new GH_Structure<GH_Line>();
        for (var i = 0; i < invalid.Count; i++)
        {
            var path = new GH_Path(i);
            rays.EnsurePath(path);
            foreach (var ray in invalid[i].Rays)
                if (ray.Ray.IsValid) rays.Append(new GH_Line(ray.Ray), path);
        }
        da.SetDataTree(9, rays);
    }
}
