using Galago.Core.Obstacles;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class BuildingAssemblyComponent()
    : GalagoComponent("Building Assembly", "Assembly", "Group opaque building parts and transparent glazing under one obstacle ID.", "2 Obstacle", "building_obstacle.png")
{
    public override Guid ComponentGuid => new("87CB68BE-1948-49E4-AD43-DAB2CC697165");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddGeometryParameter("Opaque Geometry", "Opaque", "Walls, frames and other parts that stop sight rays.", GH_ParamAccess.list);
        p.AddGeometryParameter("Transparent Geometry", "Transparent", "Glazing that sight rays cross. Valid open and closed geometry is accepted.", GH_ParamAccess.list);
        p.AddTextParameter("Obstacle ID", "ID", "Optional stable ID shared by all parts.", GH_ParamAccess.item, "");
        p[0].Optional = p[1].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new ObstacleParameter(), "Obstacle", "Obstacle", "Connect to Visibility Scene or Quick Visibility Graph.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var opaque = new List<GeometryBase>();
        var transparent = new List<GeometryBase>();
        var id = "";
        da.GetDataList(0, opaque);
        da.GetDataList(1, transparent);
        if (opaque.Count == 0 && transparent.Count == 0)
        {
            if (RuntimeMessageLevel != GH_RuntimeMessageLevel.Error)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    "Connect geometry to Opaque Geometry or Transparent Geometry.");
            return;
        }
        da.GetData(2, ref id);
        try { da.SetData(0, new ObstacleGoo(new BuildingAssembly(opaque, transparent, id))); }
        catch (ArgumentException error) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message); }
    }
}
