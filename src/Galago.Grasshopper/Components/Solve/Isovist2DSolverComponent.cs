using Galago.Core.Fov;

namespace Galago.Grasshopper.Components;

public sealed class Isovist2DSolverComponent()
    : SceneSolverComponent("Isovist 2D", "Iso2D", "Build sampled horizontal visibility boundaries.", "isovist_2d_solver.png", FovKind.TwoDimensional)
{
    public override Guid ComponentGuid => new("F71F760F-F09E-4969-8F28-C00C185E9C11");
}
