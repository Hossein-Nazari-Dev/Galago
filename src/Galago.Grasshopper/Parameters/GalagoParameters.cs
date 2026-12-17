namespace Galago.Grasshopper.Parameters;

public sealed class FovParameter()
    : GalagoParameter<FovGoo>("FOV", "Angular coverage, orientation and view depth.", "0 FOV", "param_fov.png")
{
    public override Guid ComponentGuid => new("D4D6B6F2-4E79-47C4-B01D-5561FBC5B758");
}

public sealed class PointObserverParameter()
    : GalagoParameter<PointObserverGoo>("Point Observer", "Single observer with an eye point and field of view.", "1 Observer", "param_pointobserver.png")
{
    public override Guid ComponentGuid => new("6659CBC9-41FD-4840-85B7-F2A97D0BDC26");
}

public sealed class ObserverGridParameter()
    : GalagoParameter<ObserverGridGoo>("Grid Observer", "Observer grid with sampling points and cell topology.", "1 Observer", "param_observergrid.png")
{
    public override Guid ComponentGuid => new("33F7B028-0844-43BC-B47B-67FAFB7A3032");
}

public sealed class ObstacleParameter()
    : GalagoParameter<ObstacleGoo>("Obstacle", "Tagged geometry that blocks visibility.", "2 Obstacle", "param_obstacle.png")
{
    public override Guid ComponentGuid => new("29427E56-2540-447A-BDE8-21A4A7DC6DA6");
}

public sealed class SceneParameter()
    : GalagoParameter<SceneGoo>("Scene", "Observer sources and obstacles prepared for a Galago solver.", "3 Solve", "param_scene.png")
{
    public override Guid ComponentGuid => new("4FBD1B65-6FB0-4873-8F34-E4E09F83959F");
}

public sealed class ResultsParameter()
    : GalagoParameter<ResultsGoo>("Results", "Stored Galago visibility results.", "4 Results", "param_results.png")
{
    public override Guid ComponentGuid => new("C6C27DAA-7767-4CAA-BD88-3DEB3DE8F22D");
}

public sealed class ResultFilterParameter()
    : GalagoParameter<ResultFilterGoo>("Filter", "Shared result filter from Apply Filter.", "4 Results", "param_results.png")
{
    public override Guid ComponentGuid => new("60B6377B-8CB5-4A38-91E8-60E756D2FDF2");
}

public sealed class MetricDataParameter()
    : GalagoParameter<MetricDataGoo>("Metric Data", "Numeric metric values keyed by observer ID.", "4 Results", "param_metricdata.png")
{
    public override Guid ComponentGuid => new("EF0E30A8-4939-4E93-8A00-AB2FB27F1396");
}

public sealed class HeatmapParameter()
    : GalagoParameter<HeatmapGoo>("Heatmap", "Heatmap mesh, cell values and legend data.", "4 Results", "param_heatmap.png")
{
    public override Guid ComponentGuid => new("3298A3F0-05C4-40DF-9618-B08568D71106");
}

public sealed class HeatmapStyleParameter()
    : GalagoParameter<HeatmapStyleGoo>("Heatmap Style", "Color scale and palette for a heatmap.", "4 Results", "param_heatmapstyle.png")
{
    public override Guid ComponentGuid => new("37611D00-CC56-4B4D-A796-AD223EDE7E30");
}

public sealed class AngularLimitsParameter()
    : GalagoParameter<AngularLimitsGoo>("Angular Limits", "Active region from Angular Map.", "0 FOV", "param_fov.png")
{
    public override Guid ComponentGuid => new("66721349-1037-46DE-BE8E-47843A05DC4C");
}

public sealed class SampledFovParameter()
    : GalagoParameter<SampledFovGoo>("Sampled FOV", "Connect to an observer or Preview.", "0 FOV", "param_fov.png")
{
    public override Guid ComponentGuid => new("4768AF5A-0762-4797-91DD-D12D216124DD");
}

public sealed class SolverOptionsParameter()
    : GalagoParameter<SolverOptionsGoo>("Options", "Shared solver settings.", "3 Solve", "param_scene.png")
{
    public override Guid ComponentGuid => new("F0C1AB77-4DA9-48C1-9A29-19E31DC43921");
}

public sealed class SceneOptionsParameter()
    : GalagoParameter<SceneOptionsGoo>("Scene Options", "Observer clearances.", "3 Solve", "param_scene.png")
{
    public override Guid ComponentGuid => new("17C35477-B045-495A-BCAA-18290015BBD1");
}

public sealed class CellObserverSourceParameter()
    : GalagoParameter<CellObserverSourceGoo>("Observer Collection", "Observers with heatmap cells.", "1 Observer", "grid_observer.png")
{
    public override Guid ComponentGuid => new("A956CF23-ED89-489A-8B1B-CA18321702BD");
}
