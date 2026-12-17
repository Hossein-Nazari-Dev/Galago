using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Rhino;

namespace Galago.Grasshopper;

internal static class AngleInput
{
    internal static double ToRadians(IGH_Param parameter, double value)
    {
        var useDegrees = parameter is Param_Number { AngleParameter: true, UseDegrees: true };
        return useDegrees ? RhinoMath.ToRadians(value) : value;
    }
}
