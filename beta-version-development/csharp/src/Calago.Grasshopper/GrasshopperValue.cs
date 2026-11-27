using Grasshopper.Kernel.Types;

namespace Calago.Grasshopper;

internal static class GrasshopperValue
{
    public static object? Unwrap(object? value)
    {
        while (value is IGH_Goo goo)
        {
            var scriptValue = goo.ScriptVariable();
            if (ReferenceEquals(scriptValue, value))
                break;
            value = scriptValue;
        }

        return value;
    }
}
