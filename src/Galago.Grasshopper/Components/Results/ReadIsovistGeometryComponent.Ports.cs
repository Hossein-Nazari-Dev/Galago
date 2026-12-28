using Galago.Core.Fov;
using Galago.Core.Results;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;

namespace Galago.Grasshopper.Components;

public sealed partial class ReadIsovistGeometryComponent : IGH_VariableParameterComponent
{
    [Flags]
    private enum Output
    {
        ObserverIds = 1 << 0, Boundaries = 1 << 1, Rays = 1 << 2, HitRays = 1 << 3,
        EndPoints = 1 << 4, HitPoints = 1 << 5, HitFlags = 1 << 6, ObstacleIds = 1 << 7,
        ObstacleTypes = 1 << 8, Meshes = 1 << 9, Merged = 1 << 10, GraphNodes = 1 << 11,
        GraphEdges = 1 << 12, GraphTargets = 1 << 13, Opaque = 1 << 14,
        Transparent = 1 << 15, Plant = 1 << 16
    }

    private static readonly Output[] OutputOrder = Enum.GetValues<Output>();
    private static readonly string[] OutputNames = [
        "Observer IDs", "Isovist Boundaries", "Traced Rays", "Hit Rays", "End Points",
        "Hit Points", "Obstacle Hit?", "Obstacle IDs", "Obstacle Types", "Isovist Meshes",
        "Merged Boundaries", "Graph Nodes", "Graph Edges", "Graph Target IDs",
        "Opaque Hit Points", "Transparent Hit Points", "Plant Hit Points"
    ];

    private Output requested = Output.ObserverIds;

    private static Output OutputsFor(IsovistResultSet results)
    {
        if (results.Graph is not null)
            return Output.ObserverIds | Output.GraphNodes | Output.GraphEdges | Output.GraphTargets;

        var target = Output.ObserverIds | Output.Rays | Output.HitRays | Output.EndPoints |
            Output.HitPoints | Output.HitFlags | Output.ObstacleIds | Output.ObstacleTypes |
            Output.Opaque | Output.Transparent | Output.Plant;
        if (results.Results.Any(row => row.FovKind == FovKind.TwoDimensional || row.Boundary is not null) ||
            results.Grids.Any(grid => grid.Kind == FovKind.TwoDimensional))
            target |= Output.Boundaries | Output.Merged;
        if (results.Results.Any(row => row.FovKind == FovKind.ThreeDimensional || row.BoundaryMesh is not null) ||
            results.Grids.Any(grid => grid.Kind == FovKind.ThreeDimensional))
            target |= Output.Meshes;
        return target;
    }

    private static Output PortKind(IGH_Param port)
    {
        var index = Array.IndexOf(OutputNames, port.Name);
        return index >= 0 ? OutputOrder[index] : 0;
    }

    private static IGH_Param CreateOutput(Output kind)
    {
        (IGH_Param Param, string Nickname, string Description) spec = kind switch
        {
            Output.ObserverIds => (new Param_String(), "Obs. IDs", "Observer id for each result branch."),
            Output.Boundaries => (new Param_Curve(), "Boundaries", "Available sampled boundaries in result order. Use Inspect Results for invalid observers."),
            Output.Rays => (new Param_Line(), "Rays", "Solved rays matching Filter, grouped by observer branch."),
            Output.HitRays => (new Param_Line(), "Hit Rays", "Rays stopped by obstacles, grouped by observer branch."),
            Output.EndPoints => (new Param_Point(), "End Points", "End point of each solved ray, grouped by observer branch."),
            Output.HitPoints => (new Param_Point(), "Hit Points", "Points where rays stopped, grouped by observer branch."),
            Output.HitFlags => (new Param_Boolean(), "Hit?", "True when the corresponding ray stopped at an obstacle matching Filter."),
            Output.ObstacleIds => (new Param_String(), "Obst. IDs", "Hit obstacle id for each ray, grouped by observer branch."),
            Output.ObstacleTypes => (new Param_String(), "Obst. Types", "Hit obstacle type for each ray, grouped by observer branch."),
            Output.Meshes => (new Param_Mesh(), "Meshes", "Closed sampled 3D boundaries grouped by observer."),
            Output.Merged => (new Param_Curve(), "Merged", "Connect this output or enable Preview Merged Boundaries to union valid 2D isovists at each eye elevation."),
            Output.GraphNodes => (new Param_Point(), "Nodes", "Eye positions in Observer IDs order for Visibility Graph results."),
            Output.GraphEdges => (new Param_Line(), "Edges", "Visibility lines grouped by source index. Undirected links are reported once."),
            Output.GraphTargets => (new Param_String(), "Target IDs", "Target observer IDs aligned with Graph Edges."),
            Output.Opaque => (new Param_Point(), "Opaque Hits", "Stops on opaque non-plant obstacles, grouped by observer branch."),
            Output.Transparent => (new Param_Point(), "Transparent Hits", "Sight-ray crossings on transparent geometry before the ray ends, grouped by observer branch."),
            Output.Plant => (new Param_Point(), "Plant Hits", "Passages through and stops on plants, grouped by observer branch."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        spec.Param.Name = OutputNames[Array.IndexOf(OutputOrder, kind)];
        spec.Param.NickName = spec.Nickname;
        spec.Param.Description = spec.Description;
        spec.Param.Access = kind is Output.ObserverIds or Output.Boundaries or Output.Merged or Output.GraphNodes
            ? GH_ParamAccess.list : GH_ParamAccess.tree;
        return spec.Param;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        foreach (var kind in OutputOrder)
        {
            var port = CreateOutput(kind);
            p.AddParameter(port, port.Name, port.NickName, port.Description, port.Access);
        }
    }

    protected override void BeforeSolveInstance()
    {
        requested = Output.ObserverIds;
        mergedRequested = WantsMergedBoundaries();
        base.BeforeSolveInstance();
    }

    protected override void AfterSolveInstance()
    {
        base.AfterSolveInstance();
        if (RequiredOutputs() == AvailableOutputs()) return;
        OnPingDocument()?.ScheduleSolution(1, document =>
        {
            if (OnPingDocument() != document) return;
            var target = RequiredOutputs();
            if (target == AvailableOutputs()) return;
            SyncOutputs(target);
            ExpireSolution(false);
        });
    }

    private Output AvailableOutputs() => Params.Output.Aggregate((Output)0, (mask, port) => mask | PortKind(port));

    private Output RequiredOutputs() => Params.Output.Where(port => port.Recipients.Count > 0)
        .Aggregate(requested, (mask, port) => mask | PortKind(port));

    private void SyncOutputs(Output target)
    {
        foreach (var port in Params.Output.ToArray())
            if ((target & PortKind(port)) == 0 && port.Recipients.Count == 0)
                Params.UnregisterOutputParameter(port);

        var index = 0;
        foreach (var kind in OutputOrder)
        {
            if ((target & kind) == 0) continue;
            if (index >= Params.Output.Count || PortKind(Params.Output[index]) != kind)
                Params.RegisterOutputParam(CreateOutput(kind), index);
            index++;
        }
        Params.OnParametersChanged();
        Attributes?.ExpireLayout();
    }

    public bool CanInsertParameter(GH_ParameterSide side, int index) => false;
    public bool CanRemoveParameter(GH_ParameterSide side, int index) => false;
    public IGH_Param CreateParameter(GH_ParameterSide side, int index) => null!;
    public bool DestroyParameter(GH_ParameterSide side, int index) => false;
    public void VariableParameterMaintenance() { }
}
