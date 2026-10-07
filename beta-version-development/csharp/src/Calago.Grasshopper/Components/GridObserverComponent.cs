using Calago.Core.Fov;
using Calago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class GridObserverComponent()
    : CalagoComponent("Grid Observer", "GObserver", "Create a grid observer.", "Setup")
{
    public override Guid ComponentGuid => new("D1014358-8204-4D8D-AD53-445958EBAA47");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddCurveParameter("Boundary", "B", "Planar closed boundary.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Spacing", "S", "Requested spacing.", GH_ParamAccess.item, 1.0);
        pManager.AddNumberParameter("Eye Height", "H", "Eye height.", GH_ParamAccess.item, 0.0);
        pManager.AddGenericParameter("FOV", "F", "FOV object.", GH_ParamAccess.item);
        pManager.AddTextParameter("Grid Id", "ID", "Optional grid id.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Grid", "G", "Grid observer object.", GH_ParamAccess.item);
        pManager.AddGenericParameter("Observers", "O", "Point observers.", GH_ParamAccess.list);
        pManager.AddMeshParameter("Grid Mesh", "M", "Grid mesh.", GH_ParamAccess.item);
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

        var grid = new GridObserver(boundary, spacing, eyeHeight, fovObject as IFov, string.IsNullOrWhiteSpace(gridId) ? null : gridId);
        da.SetData(0, grid);
        da.SetDataList(1, grid.Observers);
        da.SetData(2, grid.Mesh);
    }
}
