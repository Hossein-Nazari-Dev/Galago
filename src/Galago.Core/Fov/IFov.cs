namespace Galago.Core.Fov;

public interface IFov
{
    FovKind Kind { get; }
    double Depth { get; }
}
