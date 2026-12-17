using Galago.Core.Fov;
using Rhino.Geometry;

namespace Galago.Core.Observers;

public sealed class PointObserver : IObserver
{
    private static int _counter;

    public PointObserver(Point3d position, double eyeHeight = 0.0, SampledFov? sampledFov = null, string? observerId = null, string? observerSetId = null)
    {
        if (!position.IsValid)
            throw new ArgumentException("Position is invalid.", nameof(position));
        if (!double.IsFinite(eyeHeight))
            throw new ArgumentException("Eye height must be finite.", nameof(eyeHeight));

        EyeHeight = eyeHeight;
        Position = position;
        Eye = new Point3d(position.X, position.Y, position.Z + eyeHeight);
        SampledFov = sampledFov;
        ObserverSetId = observerSetId;
        ObserverId = string.IsNullOrWhiteSpace(observerId) ? $"obs_{_counter++:000}" : observerId;
    }

    public string ObserverId { get; }
    public string? ObserverSetId { get; }
    public double EyeHeight { get; }
    public Point3d Position { get; }
    public Point3d Eye { get; }
    public SampledFov? SampledFov { get; }
    public IFov? Fov => SampledFov?.Fov;
    public int? GridIndex { get; init; }
    public int? GridRow { get; init; }
    public int? GridColumn { get; init; }

    public override string ToString() => $"PointObserver(id={ObserverId}, eye={Eye})";
}
