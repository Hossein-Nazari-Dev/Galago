using Calago.Core.Fov;
using Rhino.Geometry;

namespace Calago.Core.Observers;

public interface IObserver
{
    string ObserverId { get; }
    string? ObserverSetId { get; }
    Point3d Position { get; }
    Point3d Eye { get; }
    IFov? Fov { get; }
}
