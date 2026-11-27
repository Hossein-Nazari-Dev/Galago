using Calago.Core.Results;
using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class InspectResultsComponent()
    : CalagoComponent("Inspect Results", "CheckResults", "Inspect stored solve status and exclusions without rerunning visibility. A valid solve status is not a geometric accuracy certificate.", "Debug")
{
    public override Guid ComponentGuid => new("B8D83DB0-A714-4A90-82A6-5575865011D0");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddGenericParameter("Results", "R", "Stored results from either visibility solver or Quick Isovist 2D.", GH_ParamAccess.item);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddTextParameter("Summary", "Report", "Counts and recorded overall status. Connect to a Panel.", GH_ParamAccess.list);
        p.AddTextParameter("Observer IDs", "IDs", "Solved observer IDs, aligned with statuses and counts below.", GH_ParamAccess.list);
        p.AddTextParameter("Observer Statuses", "Status", "Recorded status for each solved observer.", GH_ParamAccess.list);
        p.AddIntegerParameter("Ray Counts", "Rays", "Ray count per solved observer.", GH_ParamAccess.list);
        p.AddIntegerParameter("Obstacle Hit Counts", "Hits", "Hit count per solved observer; zero hits can be valid free space.", GH_ParamAccess.list);
        p.AddTextParameter("Excluded Observer IDs", "Excluded", "Observers skipped by the solver. They have no result row.", GH_ParamAccess.list);
        p.AddTextParameter("Invalid Observer IDs", "Invalid", "Solved observers whose status is not valid_1d or valid_2d.", GH_ParamAccess.list);
        p.AddTextParameter("Warnings", "Warnings", "Stored warnings and duplicate-ID diagnostics. No geometry is recomputed.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? input = null;
        if (!da.GetData(0, ref input) || GrasshopperValue.Unwrap(input) is not IsovistResultSet set)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from a Galago solver.");
            return;
        }

        var invalid = set.Results.Where(r => r.Status is not ("valid_1d" or "valid_2d")).Select(r => r.ObserverId).ToList();
        var warnings = set.Warnings.Concat(set.Results.SelectMany(r => r.Warnings)).Distinct().ToList();
        var duplicates = set.ObserverIds.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
            warnings.Add($"Duplicate observer IDs: {string.Join(", ", duplicates)}. Metric lookup requires unique IDs.");
        if (set.Count == 0)
            warnings.Add("No solved observers. Check scene inputs and excluded observer IDs.");
        if (invalid.Count > 0)
            warnings.Add($"{invalid.Count} observers have an invalid solve status.");
        if (warnings.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "See the Warnings output for diagnostics.");

        da.SetDataList(0, new[] { $"Status: {set.Status}", $"Solved observers: {set.Count}", $"Excluded observers: {set.ExcludedObserverIds.Count}", $"Invalid results: {invalid.Count}", $"Total rays: {set.Results.Sum(r => (long)r.RayCount)}", "Stored status only; geometric accuracy has not been revalidated." });
        da.SetDataList(1, set.ObserverIds);
        da.SetDataList(2, set.Statuses);
        da.SetDataList(3, set.Results.Select(r => r.RayCount));
        da.SetDataList(4, set.Results.Select(r => r.HitCount));
        da.SetDataList(5, set.ExcludedObserverIds.OrderBy(id => id, StringComparer.Ordinal));
        da.SetDataList(6, invalid);
        da.SetDataList(7, warnings);
    }
}
