using Galago.Core.Fov;

namespace Galago.Grasshopper.Components;

public sealed class Isovist1DSolverComponent()
    : SceneSolverComponent("Line of Sight", "LOS", "Trace the first visible hit for each single-direction observer.", "line_of_sight.png", FovKind.OneDimensional)
{
    public override Guid ComponentGuid => new("AE405D56-6292-4301-B54E-B6280BF0E9A6");
}
