using Grasshopper.Kernel;

namespace Calago.Grasshopper.Components;

public sealed class MetricNamesComponent()
    : CalagoComponent("Metric Keys", "Keys", "Output the valid metric names used by Select Metric and result readers.", "Results")
{
    private static readonly string[] Names =
    [
        "area",
        "perimeter",
        "min_distance",
        "mean_distance",
        "max_distance",
        "radial_spread",
        "circularity",
        "inverse_circularity",
        "drift_magnitude",
        "drift_angle",
        "hit_count",
        "miss_count",
        "ray_count",
        "hit_ratio",
        "building_hit_count",
        "tree_hit_count",
        "convex_deficiency",
        "area_moment_elongation"
    ];

    public override Guid ComponentGuid => new("C7B9CB94-0F61-4C8B-A2AD-1F46AC51F68E");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Metric Keys", "Keys", "Exact text keys for the Metric Key input of Select Metric.", GH_ParamAccess.list);
        pManager.AddTextParameter("Default Key", "Default", "Default metric key: area.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        da.SetDataList(0, Names);
        da.SetData(1, "area");
    }
}
