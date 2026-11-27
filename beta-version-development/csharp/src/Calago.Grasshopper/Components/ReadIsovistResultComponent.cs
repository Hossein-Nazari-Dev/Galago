using Calago.Core.Metrics;
using Calago.Core.Results;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class ReadIsovistResultComponent()
    : CalagoComponent("Isovist Metrics", "Metrics", "Read numeric metrics from an isovist result set.", "Results")
{
    public override Guid ComponentGuid => new("E67A7A70-0421-4AA9-A7D8-24C9030E4C0A");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Stored results from a solver or Quick Isovist 2D.", GH_ParamAccess.item);
        pManager.AddVectorParameter("Reference Direction", "V", "Reference direction used to report drift_angle in degrees. Defaults to World X.", GH_ParamAccess.item, Vector3d.XAxis);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Observer IDs", "ID", "Observer id for each result row.", GH_ParamAccess.list);
        pManager.AddTextParameter("Statuses", "S", "Solve status for each observer result.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Areas", "A", "Area of each 2D isovist boundary.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Perimeters", "P", "Perimeter length of each isovist boundary.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Shortest Ray Distances", "Min", "Shortest solved ray distance for each observer.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Mean Ray Distances", "Mean", "Average solved ray distance for each observer.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Longest Ray Distances", "Max", "Longest solved ray distance for each observer.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Ray Distance Std Dev", "Std", "Standard deviation of solved ray distances.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Circularities", "Circ", "Compactness score: 1 is circle-like, lower values are less compact.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Inverse Circularities", "InvC", "Inverse compactness score. Higher values indicate less circle-like forms.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Centroid Offset", "Offset", "Distance from observer eye to isovist centroid in the XY plane.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Centroid Direction (deg)", "Angle", "Signed angle from reference direction to centroid drift direction.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Hit Counts", "Hit", "Number of rays that hit an obstacle.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Building Hit Counts", "BHit", "Number of obstacle hits classified as building.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Tree Hit Counts", "THit", "Number of obstacle hits classified as tree.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Range Limit Counts", "Range", "Number of rays that reached the view distance without an obstacle hit.", GH_ParamAccess.list);
        pManager.AddIntegerParameter("Ray Counts", "Ray", "Total number of solved rays for each observer.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Hit Ratios", "HR", "Hit count divided by ray count.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Convex Deficiencies", "CD", "Difference between convex hull area and isovist area, normalized by hull area.", GH_ParamAccess.list);
        pManager.AddNumberParameter("Area Moment Elongations", "AME", "Shape elongation from polygon area moments. 1 is balanced; larger values are more elongated.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        var referenceDirection = Vector3d.XAxis;
        if (!da.GetData(0, ref resultObject) || GrasshopperValue.Unwrap(resultObject) is not IsovistResultSet resultSet)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from a Galago solver or Quick Isovist 2D.");
            return;
        }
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
