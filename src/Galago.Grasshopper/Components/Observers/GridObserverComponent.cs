using Galago.Grasshopper.Parameters;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class GridObserverComponent()
    : GalagoComponent("Grid Observer", "GridObs", "Create a grid of point observers inside a planar boundary.", "1 Observer", "grid_observer.png")
{
    public override Guid ComponentGuid => new("D1014358-8204-4D8D-AD53-445958EBAA47");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddCurveParameter("Boundary", "Boundary", "Closed planar boundary that defines where observer points are generated.", GH_ParamAccess.item);
        pManager.AddNumberParameter("Grid Spacing", "Spacing", "Requested grid spacing. The final spacing is redistributed to fit the boundary extents.", GH_ParamAccess.item, 1.0);
        pManager.AddNumberParameter("Eye Offset Z", "Eye Z", "Vertical offset applied to every generated observer point.", GH_ParamAccess.item, 0.0);
        pManager.AddParameter(new SampledFovParameter(), "Sampled FOV", "Sampled", "Connect Sample FOV to set directions for every observer.", GH_ParamAccess.item);
        pManager.AddTextParameter("Grid ID", "ID", "Optional stable id used as the prefix for generated observer ids.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddParameter(new ObserverGridParameter(), "Grid Observer", "Grid", "Grid observer object. Connect to Observer Sources in Visibility Scene or Preview. Results retain this grid for Heatmap.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        Curve? boundary = null;
        var spacing = 1.0;
        var eyeHeight = 0.0;
        object? sampledObject = null;
        var gridId = "";
        if (!da.GetData(0, ref boundary) || boundary is null)
            return;
        da.GetData(1, ref spacing);
        da.GetData(2, ref eyeHeight);
        da.GetData(3, ref sampledObject);
        da.GetData(4, ref gridId);

        if (GrasshopperValue.Unwrap(sampledObject) is not SampledFov sampled)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Sample FOV to the Sampled FOV input.");
            return;
        }

        GridObserver grid;
        try
        {
            grid = new GridObserver(boundary, spacing, eyeHeight, sampled, gridId);
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
            return;
        }
        da.SetData(0, new ObserverGridGoo(grid));
    }
}
