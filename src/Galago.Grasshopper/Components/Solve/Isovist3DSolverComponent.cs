using Galago.Core.Fov;

namespace Galago.Grasshopper.Components;

public sealed class Isovist3DSolverComponent()
    : SceneSolverComponent("Isovist 3D", "Iso3D", "Build sampled spatial visibility meshes from a spatial or cone FOV.", "isovist_3d_solver.png", FovKind.ThreeDimensional)
{
    public override Guid ComponentGuid => new("BB8ED630-B043-4096-AEFF-52E501616CC7");
}
