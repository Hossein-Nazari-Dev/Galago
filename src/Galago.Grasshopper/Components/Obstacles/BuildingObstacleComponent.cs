using Galago.Grasshopper.Parameters;
using Galago.Core.Obstacles;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class BuildingObstacleComponent()
    : GalagoComponent("Building Obstacle", "Building", "Wrap blocking geometry as a building obstacle.", "2 Obstacle", "building_obstacle.png")
{
    public override Guid ComponentGuid => new("4E23E726-6D00-46E5-A558-B8870674D6AF");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGeometryParameter("Geometry", "Geometry", "Valid Brep (including polysurfaces), Mesh, Surface, or Extrusion. Open and closed geometry are accepted.", GH_ParamAccess.item);
        pManager.AddTextParameter("Obstacle ID", "ID", "Optional stable id reported by result rays and obstacle-type metrics.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager) =>
        pManager.AddParameter(new ObstacleParameter(), "Obstacle", "Obstacle", "Building obstacle object. Connect this to Visibility Scene or Quick Visibility Graph.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        GeometryBase? geometry = null;
        var obstacleId = "";
        if (!da.GetData(0, ref geometry) || geometry is null)
            return;
        da.GetData(1, ref obstacleId);
        try
        {
            var obstacle = new BuildingObstacle(geometry, string.IsNullOrWhiteSpace(obstacleId) ? null : obstacleId);
            da.SetData(0, new ObstacleGoo(obstacle));
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
