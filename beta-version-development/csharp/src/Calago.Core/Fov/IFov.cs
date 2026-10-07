using Rhino.Geometry;

namespace Calago.Core.Fov;

public interface IFov
{
    FovKind Kind { get; }
    double Depth { get; }
    IReadOnlyList<Vector3d> Directions { get; }
}
