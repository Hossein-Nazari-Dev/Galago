using Galago.Grasshopper.Parameters;
using Galago.Core.Obstacles;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class TreeObstacleComponent()
    : GalagoComponent("Tree Obstacle", "Tree", "Wrap blocking geometry as a tree obstacle.", "2 Obstacle", "tree_obstacle.png")
{
    public override Guid ComponentGuid => new("E9F1763B-8A67-4434-8419-5C826BA1EDE4");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGeometryParameter("Geometry", "Geometry", "Valid Brep (including polysurfaces), Mesh, Surface, or Extrusion. Open and closed geometry are accepted.", GH_ParamAccess.item);
        pManager.AddTextParameter("Obstacle ID", "ID", "Optional stable id reported by result rays and obstacle-type metrics.", GH_ParamAccess.item, "");
        pManager.AddNumberParameter("Porosity", "Porosity", "Percentage of rays that can pass through the crown. Use 5–95, or 0 for an opaque crown.", GH_ParamAccess.item, 0);
        pManager[2].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager) =>
        pManager.AddParameter(new ObstacleParameter(), "Obstacle", "Obstacle", "Tree obstacle object. Connect this to Visibility Scene or Quick Visibility Graph.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        GeometryBase? geometry = null;
        var obstacleId = "";
        if (!da.GetData(0, ref geometry) || geometry is null)
            return;
        da.GetData(1, ref obstacleId);
        var porosity = 0.0;
        if (!da.GetData(2, ref porosity) && Params.Input[2].SourceCount > 0) return;
        try
        {
            var obstacle = new TreeObstacle(geometry, obstacleId, porosity);
            da.SetData(0, new ObstacleGoo(obstacle));
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
