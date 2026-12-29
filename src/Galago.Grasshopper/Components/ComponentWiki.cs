using System.Windows.Forms;
using Galago.Grasshopper.Hub;

namespace Galago.Grasshopper.Components;

internal static class ComponentWiki
{
    // These are published section IDs. Keep them stable when component labels change.
    private static readonly Dictionary<Type, string> Anchors = new()
    {
        [typeof(RayPovComponent)] = "single-direction-fov",
        [typeof(HorizontalPovComponent)] = "horizontal-fov",
        [typeof(ConePovComponent)] = "cone-fov",
        [typeof(SpatialPovComponent)] = "spatial-fov",
        [typeof(AngularMapComponent)] = "angular-map",
        [typeof(SampleFovComponent)] = "sample-fov",

        [typeof(PointObserverComponent)] = "point-observer",
        [typeof(GridObserverComponent)] = "grid-observer",
        [typeof(PathObserverComponent)] = "path-observer",
        [typeof(SurfaceObserverComponent)] = "surface-observer",

        [typeof(BuildingObstacleComponent)] = "building-obstacle",
        [typeof(BuildingAssemblyComponent)] = "building-assembly",
        [typeof(TreeObstacleComponent)] = "tree-obstacle",

        [typeof(EnvironmentComponent)] = "scene",
        [typeof(SceneOptionsComponent)] = "scene-options",
        [typeof(SolverOptionsComponent)] = "solver-options",
        [typeof(Isovist1DSolverComponent)] = "line-of-sight",
        [typeof(Isovist1DCompactComponent)] = "quick-line-of-sight",
        [typeof(Isovist2DSolverComponent)] = "isovist-2d",
        [typeof(Isovist2DCompactComponent)] = "quick-isovist-2d",
        [typeof(Isovist3DSolverComponent)] = "isovist-3d",
        [typeof(Isovist3DCompactComponent)] = "quick-isovist-3d",
        [typeof(VisibilityGraphComponent)] = "visibility-graph",
        [typeof(QuickVisibilityGraphComponent)] = "quick-visibility-graph",

        [typeof(ApplyFilterComponent)] = "apply-filter",
        [typeof(ReadIsovistGeometryComponent)] = "result-geometry",
        [typeof(IsovistMetricsComponent)] = "result-metrics",
        [typeof(SelectMetricComponent)] = "select-metric",
        [typeof(HeatmapComponent)] = "heatmap",
        [typeof(HeatmapStyleComponent)] = "heatmap-style",
        [typeof(DeconstructHeatmapComponent)] = "deconstruct-heatmap",

        [typeof(PreviewComponent)] = "preview",
        [typeof(PreviewSceneComponent)] = "preview-scene",
        [typeof(InspectObserversComponent)] = "inspect-observers",
        [typeof(InspectResultsComponent)] = "inspect-results",
        [typeof(ReadJsonComponent)] = "read-json",
        [typeof(OpenDirectoryComponent)] = "open-directory",
        [typeof(GalagoHubComponent)] = "galago-hub"
    };

    internal static string? GetAnchor(Type componentType) => Anchors.GetValueOrDefault(componentType);

    internal static void AppendOnlineHelp(ToolStripDropDown menu, Type componentType)
    {
        if (GetAnchor(componentType) is { } anchor)
            menu.Items.Add("Online Help", null, (_, _) => HubActions.OpenWikiSection(anchor));
    }
}
