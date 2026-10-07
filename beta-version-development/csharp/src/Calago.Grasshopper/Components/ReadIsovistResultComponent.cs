using Calago.Core.Metrics;
using Calago.Core.Results;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class ReadIsovistResultComponent()
    : CalagoComponent("Read Isovist Result", "ReadIso", "Read numeric metrics from isovist results.", "Metrics")
{
    public override Guid ComponentGuid => new("E67A7A70-0421-4AA9-A7D8-24C9030E4C0A");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Result set.", GH_ParamAccess.item);
        pManager.AddVectorParameter("Reference Direction", "V", "Reference direction for drift angle.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Observer Ids", "ID", "Observer ids.", GH_ParamAccess.list);
        pManager.AddTextParameter("Statuses", "S", "Result statuses.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Areas", "A", "Isovist areas.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Perimeters", "P", "Isovist perimeters.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Min Distances", "Min", "Minimum ray distances.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Mean Distances", "Mean", "Mean ray distances.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Max Distances", "Max", "Maximum ray distances.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Radial Spreads", "Std", "Distance standard deviations.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Circularities", "Circ", "Circularity values.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Inverse Circularities", "InvC", "Inverse circularity values.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Drift Magnitudes", "Drift", "Centroid drift magnitudes.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Drift Angles", "Ang", "Centroid drift angles in degrees.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Hit Counts", "Hit", "Hit counts.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Building Hit Counts", "BHit", "Building hit counts.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Tree Hit Counts", "THit", "Tree hit counts.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Miss Counts", "Miss", "Miss counts.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Ray Counts", "Ray", "Ray counts.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Hit Ratios", "HR", "Hit ratios.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Convex Deficiencies", "CD", "Convex deficiency values.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Area Moment Elongations", "AME", "Area moment elongation values.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        var referenceDirection = Vector3d.XAxis;
        if (!da.GetData(0, ref resultObject) || resultObject is not IsovistResultSet resultSet)
            return;
        da.GetData(1, ref referenceDirection);

        var metrics = resultSet.Results
            .Select(result => new IsovistMetrics(result, referenceDirection))
            .ToList();

        da.SetDataList(0, resultSet.ObserverIds);
        da.SetDataList(1, resultSet.Statuses);
        da.SetDataList(2, metrics.Select(metric => metric.Area));
        da.SetDataList(3, metrics.Select(metric => metric.Perimeter));
        da.SetDataList(4, metrics.Select(metric => metric.MinDistance));
        da.SetDataList(5, metrics.Select(metric => metric.MeanDistance));
        da.SetDataList(6, metrics.Select(metric => metric.MaxDistance));
        da.SetDataList(7, metrics.Select(metric => metric.RadialSpread));
        da.SetDataList(8, metrics.Select(metric => metric.Circularity));
        da.SetDataList(9, metrics.Select(metric => metric.InverseCircularity));
        da.SetDataList(10, metrics.Select(metric => metric.DriftMagnitude));
        da.SetDataList(11, metrics.Select(metric => metric.DriftAngle));
        da.SetDataList(12, metrics.Select(metric => metric.HitCount));
        da.SetDataList(13, metrics.Select(metric => metric.BuildingHitCount));
        da.SetDataList(14, metrics.Select(metric => metric.TreeHitCount));
        da.SetDataList(15, metrics.Select(metric => metric.MissCount));
        da.SetDataList(16, metrics.Select(metric => metric.RayCount));
        da.SetDataList(17, metrics.Select(metric => metric.HitRatio));
        da.SetDataList(18, metrics.Select(metric => metric.ConvexDeficiency));
        da.SetDataList(19, metrics.Select(metric => metric.AreaMomentElongation));
    }
}
