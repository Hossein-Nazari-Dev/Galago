using Galago.Grasshopper.Parameters;
using Galago.Core.Fov;
using Galago.Core.Metrics;
using Galago.Core.Results;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class IsovistMetricsComponent()
    : GalagoComponent("Result Metrics", "Metrics", "Read one visibility metric per observer. Connect Metric Data to Heatmap.", "4 Results", "read_isovist_result.png")
{
    public override Guid ComponentGuid => new("245513BB-2CE9-437A-AE2D-A86C34E59C09");

    private static readonly string[] Common = ["mean_distance", "min_distance", "max_distance", "radial_spread",
        "hit_count", "miss_count", "ray_count", "hit_ratio", "building_hit_count", "tree_hit_count",
        "building_blockage_ratio", "tree_blockage_ratio", "contact_ray_count", "contact_ratio"];
    private static readonly string[] Plan = ["area", "perimeter", "circularity", "inverse_circularity",
        "drift_magnitude", "drift_angle", "convex_deficiency", "area_moment_elongation"];
    internal static string Label(string key) => System.Globalization.CultureInfo.InvariantCulture.TextInfo
        .ToTitleCase(key.Replace('_', ' '));

    internal static string[] Choices(FovKind? kind) => kind switch
    {
        FovKind.OneDimensional => ["mean_distance", "hit_count", "miss_count", "building_hit_count", "tree_hit_count",
            "building_blockage_ratio", "tree_blockage_ratio", "contact_ray_count", "contact_ratio"],
        FovKind.TwoDimensional => [.. Plan, .. Common],
        FovKind.ThreeDimensional => ["volume", .. Common],
        _ => [.. Plan, "volume", .. Common]
    };

    internal static IReadOnlyList<string> ChoicesFor(IsovistResultSet results, bool includeUnclassified = false)
    {
        if (results.Graph is not null) return VisibilityGraphData.MetricNames;
        var kind = results.Results.FirstOrDefault()?.FovKind ?? results.Grids.FirstOrDefault()?.Kind;
        return kind.HasValue || includeUnclassified ? Choices(kind) : [];
    }

    internal static bool IsValidReference(Vector3d vector) => vector.IsValid && (vector.X != 0 || vector.Y != 0);

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddParameter(new ResultsParameter(), "Results", "Results", "Stored results from any Galago solver.", GH_ParamAccess.item);
        pManager.AddTextParameter("Metric", "Metric", "Connect Select Metric to see compatible choices, or enter a metric name. Automatic follows the result family.", GH_ParamAccess.item, "Automatic");
        pManager.AddVectorParameter("Reference Direction", "Ref. Dir", "Only Drift Angle requires this vector. Its XY projection defines zero for the signed angle in degrees.", GH_ParamAccess.item);
        pManager[2].Optional = true;
        pManager.AddParameter(new ResultFilterParameter(), "Filter", "Filter", "Optional shared filter from Apply Filter.", GH_ParamAccess.item);
        pManager[3].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddParameter(new MetricDataParameter(), "Metric Data", "Data", "Grid metric data object. Connect this to Heatmap.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Values", "Values", "Metric values in observer order; null means unavailable.", GH_ParamAccess.list);
        pManager.AddTextParameter("Observer IDs", "Obs. IDs", "Observer ids matching the metric values.", GH_ParamAccess.list);
        pManager.AddTextParameter("Missing Value Observer IDs", "Missing IDs", "Observers whose selected metric is unavailable or nonfinite.", GH_ParamAccess.list);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;

        if (!da.GetData(0, ref resultObject) || GrasshopperValue.Unwrap(resultObject) is not IsovistResultSet resultSet)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from any Galago solver.");
            return;
        }
        if (!ApplyFilterComponent.TryReadFilter(this, da, 3, resultSet, out var filter)) return;
        var selection = "Automatic";
        if (!da.GetData(1, ref selection)) return;
        var choices = ChoicesFor(resultSet, includeUnclassified: true);
        var key = selection.Trim().Replace(' ', '_').ToLowerInvariant();
        var metricName = key == "automatic" ? (filter?.FiltersContacts == true ? "contact_ratio" : choices[0]) : key;
        if (!choices.Contains(metricName))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                $"Metric '{selection}' is unavailable for these Results. Choose Automatic or another metric in Select Metric.");
            return;
        }

        Vector3d? referenceDirection = null;
        if (metricName == "drift_angle")
        {
            var direction = Vector3d.Unset;
            if (!da.GetData(2, ref direction) || !IsValidReference(direction))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    "Drift Angle requires Reference Direction. Connect a vector with a nonzero XY projection.");
                return;
            }
            referenceDirection = direction;
        }

        var metricData = new GridMetricData(resultSet, metricName, referenceDirection, filter);
        var missing = metricData.MissingObserverIds;
        if (missing.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                $"Metric '{metricData.MetricName}' is unavailable for {missing.Count} observers. See Missing Value Observer IDs.");
        da.SetData(0, new MetricDataGoo(metricData));
        da.SetDataList(1, metricData.Values);
        da.SetDataList(2, metricData.ObserverIds);
        da.SetDataList(3, missing);
    }
}
