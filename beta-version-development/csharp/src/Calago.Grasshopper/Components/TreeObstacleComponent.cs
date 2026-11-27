using Calago.Core.Obstacles;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class TreeObstacleComponent()
    : CalagoComponent("Tree Obstacle", "Tree", "Wrap blocking geometry as a tree obstacle.", "Obstacles", "tree_obstacle.png")
{
    public override Guid ComponentGuid => new("E9F1763B-8A67-4434-8419-5C826BA1EDE4");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGeometryParameter("Geometry", "G", "Rhino geometry that blocks visibility and is counted as tree obstruction.", GH_ParamAccess.item);
        pManager.AddTextParameter("Obstacle ID", "ID", "Optional stable id reported by result rays and obstacle-type metrics.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Obstacle", "O", "Tree obstacle object. Connect this to Visibility Scene. Quick Isovist 2D accepts raw geometry instead.", GH_ParamAccess.item);
        pManager.AddGeometryParameter("Geometry", "G", "Resolved Rhino geometry stored inside the obstacle.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        GeometryBase? geometry = null;
        var obstacleId = "";
        if (!da.GetData(0, ref geometry) || geometry is null)
            return;
        da.GetData(1, ref obstacleId);
        var obstacle = new TreeObstacle(geometry, string.IsNullOrWhiteSpace(obstacleId) ? null : obstacleId);
        da.SetData(0, obstacle);
        da.SetData(1, obstacle.Geometry);
    }
}
