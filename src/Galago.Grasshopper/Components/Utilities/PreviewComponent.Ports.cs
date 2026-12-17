using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;

namespace Galago.Grasshopper.Components;

public sealed partial class PreviewComponent : IGH_VariableParameterComponent
{
    [Flags]
    private enum Output { Boundary = 1, Rays = 2, Eyes = 4, Grid = 8, Obstacles = 16 }
    private const Output ObserverOutputs = Output.Boundary | Output.Rays | Output.Eyes;
    private Output requested;
    private Output available;

    private static Output OutputsFor(object? source) => source switch
    {
        IFov => Output.Boundary,
        SampledFov => Output.Boundary | Output.Rays,
        IObserver => ObserverOutputs,
        ICellObserverSource => ObserverOutputs | Output.Grid,
        GalagoEnvironment scene => ObserverOutputs |
            (scene.ObserverSources.Any(o => o is ICellObserverSource) ? Output.Grid : 0) |
            (scene.Obstacles.Count > 0 ? Output.Obstacles : 0),
        _ => 0
    };

    private static Output PortKind(IGH_Param port) => port switch
    {
        Param_Curve => Output.Boundary,
        Param_Line => Output.Rays,
        Param_Point => Output.Eyes,
        Param_Mesh => Output.Grid,
        Param_Geometry => Output.Obstacles,
        _ => throw new InvalidOperationException("Unexpected Preview output.")
    };

    private static IGH_Param CreateOutput(Output kind)
    {
        IGH_Param port = kind switch
        {
            Output.Boundary => new Param_Curve { Name = "FOV Boundary", NickName = "Boundary",
                Description = "Viewing limits at the origin or each observer eye." },
            Output.Rays => new Param_Line { Name = "Sampled Rays", NickName = "Rays",
                Description = "Unobstructed rays to View Depth. Use Isovist Geometry for traced rays." },
            Output.Eyes => new Param_Point { Name = "Eye Points", NickName = "Eyes",
                Description = "Ray origins in observer order. Scene exclusions preserve index gaps." },
            Output.Grid => new Param_Mesh { Name = "Grid Mesh", NickName = "Grid",
                Description = "One mesh per grid. Scene excludes faces touching filtered observers." },
            Output.Obstacles => new Param_Geometry { Name = "Obstacles", NickName = "Obstacles",
                Description = "Scene obstacle geometry grouped by obstacle index." },
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        port.Access = GH_ParamAccess.tree;
        return port;
    }

    protected override void BeforeSolveInstance()
    {
        base.BeforeSolveInstance();
        requested = Output.Boundary;
        available = Params.Output.Aggregate((Output)0, (mask, p) => mask | PortKind(p));
    }

    protected override void AfterSolveInstance()
    {
        base.AfterSolveInstance();
        if (RequiredOutputs() == available) return;
        // Update the port list only between solutions. Use the union across input items.
        OnPingDocument()?.ScheduleSolution(1, doc =>
        {
            if (OnPingDocument() != doc || RequiredOutputs() == available) return;
            SyncOutputs(RequiredOutputs());
            ExpireSolution(false);
        });
    }

    private Output RequiredOutputs() => Params.Output.Where(p => p.Recipients.Count > 0)
        .Aggregate(requested, (mask, p) => mask | PortKind(p));

    private void SyncOutputs(Output target)
    {
        foreach (var port in Params.Output.ToArray())
            if ((target & PortKind(port)) == 0 && port.Recipients.Count == 0)
                Params.UnregisterOutputParameter(port);

        var index = 0;
        foreach (var kind in Enum.GetValues<Output>())
        {
            if ((target & kind) == 0) continue;
            if (index >= Params.Output.Count || PortKind(Params.Output[index]) != kind)
                Params.RegisterOutputParam(CreateOutput(kind), index);
            index++;
        }
        Params.OnParametersChanged();
        Attributes?.ExpireLayout();
    }

    // Grasshopper persists the generated ports. Only the source controls their layout.
    public bool CanInsertParameter(GH_ParameterSide side, int index) => false;
    public bool CanRemoveParameter(GH_ParameterSide side, int index) => false;
    public IGH_Param CreateParameter(GH_ParameterSide side, int index) => null!;
    public bool DestroyParameter(GH_ParameterSide side, int index) => false;
    public void VariableParameterMaintenance() { }
}
