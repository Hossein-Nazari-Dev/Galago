using Galago.Core.Fov;
using Galago.Core.Observers;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class SurfaceObserverComponent()
    : GalagoComponent("Surface Observer", "SurfaceObs", "Sample a surface at a chosen spacing for visibility and heatmaps.", "1 Observer", "surface_observer.png")
{
    public override Guid ComponentGuid => new("B0D1D8B2-B5EA-4C8E-B6B0-ED414BAFC739");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddGeometryParameter("Surface", "Surface", "Surface or Brep to sample, including trims. An existing mesh uses its input faces.", GH_ParamAccess.item);
        p.AddNumberParameter("Eye Offset Z", "Eye Z", "Vertical offset from the mesh in model units.", GH_ParamAccess.item, 0.0);
        p.AddParameter(new SampledFovParameter(), "Sampled FOV", "Sampled", "Connect Sample FOV to share a view direction across faces.", GH_ParamAccess.item);
        p.AddNumberParameter("Grid Spacing", "Spacing", "Target maximum mesh edge length for surface and Brep inputs, in model units.", GH_ParamAccess.item, 1.0);
        p.AddTextParameter("Surface ID", "ID", "Stable prefix for observer IDs.", GH_ParamAccess.item, "");
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new CellObserverSourceParameter(), "Observer", "Observer", "Surface observer source. Connect to Observer Sources in Scene or Preview.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        GeometryBase? geometry = null;
        object? fov = null;
        var offset = 0.0;
        var id = "";
        var spacing = 1.0;
        if (!da.GetData(0, ref geometry) || geometry is null || !da.GetData(2, ref fov)
            || GrasshopperValue.Unwrap(fov) is not SampledFov sample) return;
        da.GetData(1, ref offset);
        if (!da.GetData(3, ref spacing) && Params.Input[3].SourceCount > 0) return;
        da.GetData(4, ref id);
        try
        {
            if (geometry is Mesh mesh)
            {
                if (Params.Input[3].SourceCount > 0)
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Grid Spacing applies to Surface or Brep. Using the supplied mesh faces.");
                da.SetData(0, new CellObserverSourceGoo(new SurfaceObserver(mesh, offset, sample, id)));
                return;
            }
            if (geometry is Brep brep)
                da.SetData(0, new CellObserverSourceGoo(new SurfaceObserver(brep, spacing, offset, sample, id)));
            else if (geometry is Surface surface)
            {
                using var surfaceBrep = surface.ToBrep();
                da.SetData(0, new CellObserverSourceGoo(new SurfaceObserver(surfaceBrep, spacing, offset, sample, id)));
            }
            else
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Surface, Brep or mesh.");
        }
        catch (ArgumentException error) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message); }
    }
}
