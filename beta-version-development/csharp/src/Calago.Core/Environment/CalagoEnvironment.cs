using Calago.Core.Observers;
using Calago.Core.Obstacles;
using Calago.Core.Solvers;
using Rhino.Geometry;

namespace Calago.Core.Environment;

public sealed class CalagoEnvironment
{
    private static int _counter;

    public CalagoEnvironment(IEnumerable<object>? observers = null, IEnumerable<Obstacle>? obstacles = null, string? environmentId = null, double gridObserverClearance = 0.0)
    {
        if (!double.IsFinite(gridObserverClearance) || gridObserverClearance < 0)
            throw new ArgumentException("Grid observer clearance must be zero or greater.", nameof(gridObserverClearance));

        EnvironmentId = string.IsNullOrWhiteSpace(environmentId) ? $"env_{_counter++:000}" : environmentId;
        GridObserverClearance = gridObserverClearance;

        foreach (var source in observers ?? [])
        {
            ObserverSources.Add(source);
            switch (source)
            {
                case GridObserver grid:
                    Observers.AddRange(grid.Observers);
                    break;
                case IObserver observer:
                    Observers.Add(observer);
                    break;
                default:
                    throw new ArgumentException("Observers must be point or grid observers.", nameof(observers));
            }
        }

        Obstacles.AddRange(obstacles ?? []);
        TagGridCells();
    }

    public string EnvironmentId { get; }
    public double GridObserverClearance { get; }
    public List<object> ObserverSources { get; } = [];
    public List<IObserver> Observers { get; } = [];
    public List<Obstacle> Obstacles { get; } = [];

    internal void TagGridCells(double tolerance = 0.001)
    {
        var obstacles = Obstacles.Select(obstacle => new PreparedObstacle(obstacle)).ToList();
        foreach (var grid in ObserverSources.OfType<GridObserver>())
        {
            foreach (var cell in grid.Cells)
            {
                cell.Blocked = false;
                cell.BlockedObstacleId = null;
                cell.BlockedObstacleType = null;

                var eye = cell.Center + new Vector3d(0, 0, grid.EyeHeight);
                foreach (var obstacle in obstacles)
                {
                    if (!obstacle.ContainsOrTouches(eye, tolerance))
                        continue;

                    cell.Blocked = true;
                    cell.BlockedObstacleId = obstacle.ObstacleId;
                    cell.BlockedObstacleType = obstacle.ObstacleType;
                    break;
                }
            }
        }
    }

    public override string ToString() => $"Environment(id={EnvironmentId}, observers={Observers.Count}, obstacles={Obstacles.Count})";
}
