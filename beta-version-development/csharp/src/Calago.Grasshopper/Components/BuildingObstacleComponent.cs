using Calago.Core.Obstacles;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Calago.Grasshopper.Components;

public sealed class BuildingObstacleComponent()
    : CalagoComponent("Building Obstacle", "Building", "Wrap blocking geometry as a building obstacle.", "Obstacles", "building_obstacle.png")
{
    public override Guid ComponentGuid => new("4E23E726-6D00-46E5-A558-B8870674D6AF");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGeometryParameter("Geometry", "G", "Blocking Brep, Mesh, Surface, or Extrusion geometry. Convert other types before connecting.", GH_ParamAccess.item);
        pManager.AddTextParameter("Obstacle ID", "ID", "Optional stable id reported by result rays and obstacle-type metrics.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddGenericParameter("Obstacle", "O", "Building obstacle object. Connect this to Visibility Scene. Quick Isovist 2D accepts raw geometry instead.", GH_ParamAccess.item);
        pManager.AddGeometryParameter("Geometry", "G", "Resolved Rhino geometry stored inside the obstacle.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        GeometryBase? geometry = null;
        var obstacleId = "";
        if (!da.GetData(0, ref geometry) || geometry is null)
            return;
        da.GetData(1, ref obstacleId);
        var obstacle = new BuildingObstacle(geometry, string.IsNullOrWhiteSpace(obstacleId) ? null : obstacleId);
        da.SetData(0, obstacle);
        da.SetData(1, obstacle.Geometry);
    }
}
