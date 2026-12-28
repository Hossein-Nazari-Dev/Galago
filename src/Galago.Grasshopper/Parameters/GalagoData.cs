using Galago.Core.Solvers;
using Galago.Core.Display;
using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Metrics;
using Galago.Core.Observers;
using Galago.Core.Obstacles;
using Galago.Core.Results;

namespace Galago.Grasshopper.Parameters;

public sealed class FovGoo() : GalagoGoo<IFov>("FOV", "Angular coverage, orientation and view depth.")
{
    public FovGoo(IFov value) : this() => Value = value;
}

public sealed class PointObserverGoo() : GalagoGoo<PointObserver>("Point Observer", "Single observer with an eye point and field of view.")
{
    public PointObserverGoo(PointObserver value) : this() => Value = value;
}

public sealed class ObserverGridGoo() : GalagoGoo<GridObserver>("Grid Observer", "Observer grid with sampling points and cell topology.")
{
    public ObserverGridGoo(GridObserver value) : this() => Value = value;
}

public sealed class CellObserverSourceGoo() : GalagoGoo<ICellObserverSource>("Observer Collection", "Observers with heatmap cells.")
{
    public CellObserverSourceGoo(ICellObserverSource value) : this() => Value = value;
}

public sealed class ObstacleGoo() : GalagoGoo<Obstacle>("Obstacle", "Tagged geometry that blocks visibility.")
{
    public ObstacleGoo(Obstacle value) : this() => Value = value;
}

public sealed class SceneGoo() : GalagoGoo<GalagoEnvironment>("Scene", "Observer sources and obstacles prepared for a Galago solver.")
{
    public SceneGoo(GalagoEnvironment value) : this() => Value = value;
}

public sealed class ResultsGoo() : GalagoGoo<IsovistResultSet>("Results", "Stored Galago visibility results.")
{
    public ResultsGoo(IsovistResultSet value) : this() => Value = value;
}

public sealed class ResultFilterGoo() : GalagoGoo<ResultFilter>("Filter", "Hit classes, obstacle IDs and observer IDs.")
{
    public ResultFilterGoo(ResultFilter value) : this() => Value = value;
}

public sealed class MetricDataGoo() : GalagoGoo<GridMetricData>("Metric Data", "Numeric metric values keyed by observer ID.")
{
    public MetricDataGoo(GridMetricData value) : this() => Value = value;
}

public sealed class HeatmapGoo() : GalagoGoo<HeatmapData>("Heatmap", "Heatmap mesh, cell values and legend data.")
{
    public HeatmapGoo(HeatmapData value) : this() => Value = value;
}

public sealed class HeatmapStyleGoo() : GalagoGoo<HeatmapStyle>("Heatmap Style", "Color scale and palette for a heatmap.")
{
    public HeatmapStyleGoo(HeatmapStyle value) : this() => Value = value;
}

public sealed class AngularLimitsGoo() : GalagoGoo<AngularLimits>("Angular Limits", "Active azimuth and elevation limits for Spatial FOV.")
{
    public AngularLimitsGoo(AngularLimits value) : this() => Value = value;
}

public sealed class SampledFovGoo() : GalagoGoo<SampledFov>("Sampled FOV", "Field of view and its sampled directions.")
{
    public SampledFovGoo(SampledFov value) : this() => Value = value;
}

public sealed class SolverOptionsGoo() : GalagoGoo<SolverOptions>("Solver Options", "Settings for visibility and graph solvers.")
{
    public SolverOptionsGoo(SolverOptions value) : this() => Value = value;

    internal bool FocusOnRun { get; init; }
    internal bool GraphDirected { get; init; }
    internal bool GraphInteractive { get; init; } = true;
    internal double? GraphViewDepth { get; init; }
}

public sealed class SceneOptionsGoo() : GalagoGoo<SceneOptions>("Scene Options", "Observer clearances for Scene.")
{
    public SceneOptionsGoo(SceneOptions value) : this() => Value = value;
}
