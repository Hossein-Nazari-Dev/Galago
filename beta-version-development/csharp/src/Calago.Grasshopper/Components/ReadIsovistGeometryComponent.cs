using Calago.Core.Results;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace Calago.Grasshopper.Components;

public sealed class ReadIsovistGeometryComponent()
    : CalagoComponent("Isovist Geometry", "Geometry", "Read solved rays, hit rays, endpoints, and hit data from isovist results.", "Results")
{
    public override Guid ComponentGuid => new("7D82014B-0E0B-48B2-A155-95E3A36C6D2B");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGenericParameter("Results", "R", "Stored results from a solver or Quick Isovist 2D.", GH_ParamAccess.item);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Observer IDs", "ID", "Observer id for each result branch.", GH_ParamAccess.list);
        pManager.AddCurveParameter("Isovist Boundaries", "B", "Available sampled boundaries in result order; absent boundaries are omitted. Use Inspect Results to identify invalid observers.", GH_ParamAccess.list);
        pManager.AddLineParameter("Rays", "R", "All solved rays grouped by observer branch.", GH_ParamAccess.tree);
        pManager.AddLineParameter("Hit Rays", "HR", "Only rays that hit obstacles, grouped by observer branch.", GH_ParamAccess.tree);
        pManager.AddPointParameter("End Points", "E", "End point of every solved ray, grouped by observer branch.", GH_ParamAccess.tree);
        pManager.AddPointParameter("Hit Points", "HP", "Obstacle hit points, grouped by observer branch.", GH_ParamAccess.tree);
        pManager.AddBooleanParameter("Obstacle Hit?", "Hit?", "True when the corresponding ray hit an obstacle.", GH_ParamAccess.tree);
        pManager.AddTextParameter("Obstacle IDs", "OID", "Hit obstacle id for each ray, grouped by observer branch.", GH_ParamAccess.tree);
        pManager.AddTextParameter("Obstacle Types", "OT", "Hit obstacle type for each ray, grouped by observer branch.", GH_ParamAccess.tree);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        if (!da.GetData(0, ref resultObject) || GrasshopperValue.Unwrap(resultObject) is not IsovistResultSet resultSet)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from a Galago solver or Quick Isovist 2D.");
            return;
        }

        var rays = new GH_Structure<GH_Line>();
        var hitRays = new GH_Structure<GH_Line>();
        var endPoints = new GH_Structure<GH_Point>();
        var hitPoints = new GH_Structure<GH_Point>();
        var hitFlags = new GH_Structure<GH_Boolean>();
        var obstacleIds = new GH_Structure<GH_String>();
        var obstacleTypes = new GH_Structure<GH_String>();

        for (var resultIndex = 0; resultIndex < resultSet.Results.Count; resultIndex++)
        {
            var result = resultSet.Results[resultIndex];
            var path = new GH_Path(resultIndex);

            foreach (var ray in result.Rays)
            {
                rays.Append(new GH_Line(ray.Ray), path);
                endPoints.Append(new GH_Point(ray.EndPoint), path);
                hitFlags.Append(new GH_Boolean(ray.Hit), path);
                obstacleIds.Append(new GH_String(ray.ObstacleId ?? ""), path);
                obstacleTypes.Append(new GH_String(ray.ObstacleType ?? ""), path);

                if (!ray.Hit)
                    continue;

                hitRays.Append(new GH_Line(ray.Ray), path);
                if (ray.HitPoint is { } hitPoint)
                    hitPoints.Append(new GH_Point(hitPoint), path);
            }
        }

        da.SetDataList(0, resultSet.ObserverIds);
        da.SetDataList(1, resultSet.Boundaries);
        da.SetDataTree(2, rays);
        da.SetDataTree(3, hitRays);
        da.SetDataTree(4, endPoints);
        da.SetDataTree(5, hitPoints);
        da.SetDataTree(6, hitFlags);
        da.SetDataTree(7, obstacleIds);
        da.SetDataTree(8, obstacleTypes);
    }
}
