using Galago.Grasshopper.Parameters;
using Galago.Core.Fov;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed class SpatialPovComponent()
    : PovComponent("Spatial FOV", "SpatialFOV", "Define a 3D field of view using independent horizontal and vertical angles.", "spatial_fov.png")
{
    public override Guid ComponentGuid => new("DCDD7089-5730-4195-97BE-557AC4B399FB");

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddVectorParameter("View Direction", "View Dir", "Forward direction of the local viewing frame.", GH_ParamAccess.item, Vector3d.XAxis);
        p.AddNumberParameter("View Depth", "Depth", "Maximum view distance in model units.", GH_ParamAccess.item, 10.0);
        p.AddAngleParameter("Horizontal Angle", "H Angle", "Total horizontal opening in radians when no Angular Limits are connected.", GH_ParamAccess.item, Math.Tau);
        p.AddAngleParameter("Vertical Angle", "V Angle", "Total vertical opening in radians when no Angular Limits are connected.", GH_ParamAccess.item, Math.PI);
        p.AddVectorParameter("Up Direction", "Up Dir", "Up reference for the local viewing frame.", GH_ParamAccess.item, Vector3d.ZAxis);
        p.AddParameter(new AngularLimitsParameter(), "Angular Limits", "Limits", "Connect Angular Map to set independent limits in the local viewing frame.", GH_ParamAccess.item);
        p[5].Optional = true;
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var horizontal = Math.Tau;
        var vertical = Math.PI;
        var range = 10.0;
        var direction = Vector3d.XAxis;
        var up = Vector3d.ZAxis;
        if (!da.GetData(0, ref direction) || !da.GetData(1, ref range) || !da.GetData(4, ref up))
            return;

        if (Params.Input[5].SourceCount > 0)
        {
            AngularLimitsGoo? limitsData = null;
            if (da.GetData(5, ref limitsData) && limitsData?.Value is { } limits)
                SetFov(da, () => new SpatialPov(limits, range, direction, up));
            else
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The connected Angular Limits input has no valid angular region.");
            return;
        }

        if (da.GetData(2, ref horizontal) && da.GetData(3, ref vertical))
            SetFov(da, () => new SpatialPov(AngleInput.ToRadians(Params.Input[2], horizontal),
                AngleInput.ToRadians(Params.Input[3], vertical), range, direction, up));
    }
}
