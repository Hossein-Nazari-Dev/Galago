using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public interface IObserver
{
    string ObserverId { get; }
    string? ObserverSetId { get; }
    Point3d Position { get; }
    Point3d Eye { get; }
    SampledFov? SampledFov { get; }
    IFov? Fov => SampledFov?.Fov;
}
