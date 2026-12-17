using Galago.Core.Fov;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;

namespace Galago.Grasshopper.Components;

public sealed class AngularMapComponent()
    : GalagoComponent("Angular Map", "AngularMap", "Set an asymmetric viewing region on a flat map of the sphere.", "0 FOV", "param_observergrid.png")
{
    public override Guid ComponentGuid => new("32EABB7C-B2C5-4A92-A163-D94CCE260055");

    internal AngularLimits? PreviewLimits { get; private set; }

    public override void CreateAttributes() => m_attributes = new AngularMapAttributes(this);

    protected override void BeforeSolveInstance()
    {
        base.BeforeSolveInstance();
        PreviewLimits = null;
    }

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddAngleParameter("Left", "Left", "Angle to the left of forward. From zero to pi radians.", GH_ParamAccess.item, Math.PI / 3);
        p.AddAngleParameter("Right", "Right", "Angle to the right of forward. From zero to pi radians.", GH_ParamAccess.item, Math.PI / 3);
        p.AddAngleParameter("Down", "Down", "Angle below forward. From zero to pi over two radians.", GH_ParamAccess.item, Math.PI / 4);
        p.AddAngleParameter("Up", "Up", "Angle above forward. From zero to pi over two radians.", GH_ParamAccess.item, Math.PI / 4);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new AngularLimitsParameter(), "Angular Limits", "Limits", "Connect to Angular Limits on Spatial FOV.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var left = Math.PI / 3;
        var right = Math.PI / 3;
        var down = Math.PI / 4;
        var up = Math.PI / 4;
        if (!da.GetData(0, ref left) || !da.GetData(1, ref right) ||
            !da.GetData(2, ref down) || !da.GetData(3, ref up))
            return;

        try
        {
            var limits = new AngularLimits(
                AngleInput.ToRadians(Params.Input[0], left),
                AngleInput.ToRadians(Params.Input[1], right),
                AngleInput.ToRadians(Params.Input[2], down),
                AngleInput.ToRadians(Params.Input[3], up));
            PreviewLimits ??= limits;
            da.SetData(0, new AngularLimitsGoo(limits));
        }
        catch (ArgumentOutOfRangeException error) when (error.ParamName is "left" or "right" or "down" or "up")
        {
            var index = error.ParamName switch { "left" => 0, "right" => 1, "down" => 2, _ => 3 };
            var input = Params.Input[index];
            var limit = input is Param_Number { UseDegrees: true }
                ? (index < 2 ? "180 degrees" : "90 degrees")
                : (index < 2 ? "pi radians" : "pi/2 radians");
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"{input.Name} must be between 0 and {limit}.");
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
