using Calago.Core.Metrics;
using Calago.Core.Results;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class GridMetricsComponent()
    : CalagoComponent("Grid Metrics", "GMetrics", "Create grid metric data for heatmap.", "Metrics")
{
    public override Guid ComponentGuid => new("245513BB-2CE9-437A-AE2D-A86C34E59C09");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Result set.", GH_ParamAccess.item);
        pManager.AddTextParameter("Metric", "M", "Metric name.", GH_ParamAccess.item, "area");
        pManager.AddVectorParameter("Reference Direction", "V", "Reference direction.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Metric Data", "D", "Metric data object.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Values", "V", "Metric values.", GH_ParamAccess.list);
        pManager.AddTextParameter("Observer Ids", "ID", "Observer ids.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        var metricName = "area";
        var referenceDirection = Vector3d.XAxis;
        if (!da.GetData(0, ref resultObject) || resultObject is not IsovistResultSet resultSet)
            return;
        da.GetData(1, ref metricName);
        da.GetData(2, ref referenceDirection);

        var metricData = new GridMetricData(resultSet, metricName, referenceDirection);
        da.SetData(0, metricData);
        da.SetDataList(1, metricData.Values);
        da.SetDataList(2, metricData.ObserverIds);
    }
}
