using Calago.Core.Fov;
using Calago.Core.Observers;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class GridObserverComponent()
    : CalagoComponent("Observer Grid", "ObsGrid", "Create a grid of point observers inside a planar boundary.", "Observer", "grid_observer.png")
{
    public override Guid ComponentGuid => new("D1014358-8204-4D8D-AD53-445958EBAA47");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddCurveParameter("Boundary", "B", "Closed planar boundary that defines where observer points are generated.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Grid Spacing", "S", "Requested grid spacing. The final spacing is redistributed to fit the boundary extents.", GH_ParamAccess.item, 1.0);
        pManager.AddNumberParameter("Eye Offset Z", "Z", "Vertical offset applied to every generated observer point.", GH_ParamAccess.item, 0.0);
        pManager.AddGenericParameter("FOV", "F", "FOV object assigned to every generated observer.", GH_ParamAccess.item);
        pManager.AddTextParameter("Grid ID", "ID", "Optional stable id used as the prefix for generated observer ids.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Grid", "G", "Grid observer object. Connect this to Visibility Scene, Heatmap, or Inspect Observers.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Observers", "O", "Generated point observers. Use for inspection; keep the Grid output for normal workflows.", GH_ParamAccess.list);
        pManager.AddMeshParameter("Grid Mesh", "M", "Grid mesh topology used by Heatmap.", GH_ParamAccess.item);
        pManager.AddLineParameter("Preview Rays", "R", "Preview rays grouped by observer path. These are unsolved FOV rays, not obstacle-clipped result rays.", GH_ParamAccess.tree);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Curve? boundary = null;
        var spacing = 1.0;
        var eyeHeight = 0.0;
        object? fovObject = null;
        var gridId = "";
        if (!da.GetData(0, ref boundary) || boundary is null)
            return;
        da.GetData(1, ref spacing);
        da.GetData(2, ref eyeHeight);
        da.GetData(3, ref fovObject);
        da.GetData(4, ref gridId);

        if (GrasshopperValue.Unwrap(fovObject) is not IFov fov)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "FOV input must come from the Galago Single Ray FOV or Horizontal FOV component.");
            return;
        }

        var grid = new GridObserver(boundary, spacing, eyeHeight, fov, string.IsNullOrWhiteSpace(gridId) ? null : gridId);
        da.SetData(0, grid);
        da.SetDataList(1, grid.Observers);
        da.SetData(2, grid.Mesh);
        da.SetDataTree(3, PreviewRays(grid));
    }

    private static GH_Structure<GH_Line> PreviewRays(GridObserver grid)
    {
        var tree = new GH_Structure<GH_Line>();

        for (var observerIndex = 0; observerIndex < grid.Observers.Count; observerIndex++)
        {
            var observer = grid.Observers[observerIndex];
            var path = new GH_Path(observerIndex);
            if (observer.Fov is null)
                continue;

            foreach (var direction in observer.Fov.Directions)
            {
                var ray = new Line(observer.Eye, observer.Eye + direction * observer.Fov.Depth);
                tree.Append(new GH_Line(ray), path);
            }
        }

        return tree;
    }
}
