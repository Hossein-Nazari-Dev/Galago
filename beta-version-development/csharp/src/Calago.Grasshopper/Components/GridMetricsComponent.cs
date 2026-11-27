using Calago.Core.Metrics;
using Calago.Core.Results;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class GridMetricsComponent()
    : CalagoComponent("Select Metric", "SelectMetric", "Select one numeric metric per observer from stored results. Pass Metric Data to Heatmap.", "Results")
{
    public override Guid ComponentGuid => new("245513BB-2CE9-437A-AE2D-A86C34E59C09");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Stored results from a solver or Quick Isovist 2D.", GH_ParamAccess.item);
        pManager.AddTextParameter("Metric Key", "Key", "Metric name to map per observer, for example area, mean_distance, circularity, hit_ratio, building_hit_count, or tree_hit_count.", GH_ParamAccess.item, "area");
        pManager.AddVectorParameter("Reference Direction", "V", "Reference direction used by angle-based metrics such as drift_angle.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Metric Data", "D", "Grid metric data object. Connect this to Heatmap.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Values", "V", "Metric values in observer order; null means unavailable.", GH_ParamAccess.list);
        pManager.AddTextParameter("Observer IDs", "ID", "Observer ids matching the metric values.", GH_ParamAccess.list);
        pManager.AddTextParameter("Missing Value Observer IDs", "Missing", "Observers whose selected metric is unavailable or nonfinite.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        var metricName = "area";
        var referenceDirection = Vector3d.XAxis;
        if (!da.GetData(0, ref resultObject) || GrasshopperValue.Unwrap(resultObject) is not IsovistResultSet resultSet)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from a Galago solver or Quick Isovist 2D.");
            return;
        }
        da.GetData(1, ref metricName);
        da.GetData(2, ref referenceDirection);

        var metricData = new GridMetricData(resultSet, metricName, referenceDirection);
        var missing = metricData.MissingObserverIds;
        if (missing.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                $"Metric '{metricData.MetricName}' is unavailable for {missing.Count} observers. Affected cells are omitted. Observer IDs: {string.Join(", ", missing)}");
        da.SetData(0, metricData);
        da.SetDataList(1, metricData.Values);
        da.SetDataList(2, metricData.ObserverIds);
        da.SetDataList(3, missing);
    }
}
