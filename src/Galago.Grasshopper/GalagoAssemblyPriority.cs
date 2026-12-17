using Grasshopper;
using Grasshopper.Kernel;

namespace Galago.Grasshopper;

public sealed class GalagoAssemblyPriority : GH_AssemblyPriority
{
    public override GH_LoadingInstruction PriorityLoad()
    {
        if (IconLoader.Load() is { } icon)
            Instances.ComponentServer.AddCategoryIcon("Galago", icon);

        return GH_LoadingInstruction.Proceed;
    }
}
