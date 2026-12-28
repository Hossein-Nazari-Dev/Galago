using Galago.Core.Fov;
using Galago.Core.Solvers;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class SolverOptionsComponent()
    : GalagoComponent("Solver Options", "SolverOptions", "Shows settings for the connected visibility solvers.", "3 Solve", "solver_options.png"),
        IGH_VariableParameterComponent
{
    private const string Refine = "Refine Boundary";
    private const string Tolerance = "Intersection Tolerance";
    private const string Chord = "Chord Error";
    private const string Angle = "Angular Threshold";
    private const string Directed = "Directed";
    private const string GraphDepth = "View Depth";
    private const string Focus = "Focus on Run";
    private const string Interactive = "Interactive";
    private static readonly string[] Order = [Refine, Tolerance, Chord, Angle, Directed, GraphDepth, Focus, Interactive];

    public override Guid ComponentGuid => new("5C512C27-A14A-4665-8DE8-B83A9C6EA959");

    protected override void RegisterInputParams(GH_InputParamManager p) { }

    public override void AddedToDocument(GH_Document document)
    {
        base.AddedToDocument(document);
        document.SolutionEnd += UpdateInputsAfterSolution;
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        document.SolutionEnd -= UpdateInputsAfterSolution;
        base.RemovedFromDocument(document);
    }

    private void UpdateInputsAfterSolution(object sender, GH_SolutionEventArgs args)
    {
        if (OnPingDocument() is not { } document || !InputsNeedUpdate()) return;
        document.ScheduleSolution(1, scheduled =>
        {
            if (OnPingDocument() != scheduled || !InputsNeedUpdate()) return;
            SyncInputs();
            ExpireSolution(false);
        });
    }

    private VisibilitySolverComponent[] ConnectedSolvers() => Params.Output[0].Recipients
        .Select(port => (Port: port, Solver: port.Attributes.Parent?.DocObject as VisibilitySolverComponent))
        .Where(item => item.Solver is not null && item.Port is SolverOptionsParameter)
        .Select(item => item.Solver!)
        .ToArray();

    private string[] RequiredInputs()
    {
        var solvers = ConnectedSolvers();
        var graph = solvers.Any(solver => solver.Kind is null);
        var refine = solvers.Any(solver => solver.Kind == FovKind.TwoDimensional);
        return Order.Where(name => Params.Input.Any(port => port.Name == name && port.SourceCount > 0) ||
            (name switch
            {
                Tolerance or Focus => solvers.Length > 0,
                Directed or GraphDepth => graph,
                Interactive => solvers.Any(solver => solver is VisibilityGraphComponent),
                _ => refine
            })).ToArray();
    }

    private bool InputsNeedUpdate()
    {
        var required = RequiredInputs();
        return Params.Input.Count != required.Length || Params.Input.Any(port => !required.Contains(port.Name));
    }

    private void SyncInputs()
    {
        var required = RequiredInputs();
        foreach (var port in Params.Input.ToArray())
            if (!required.Contains(port.Name) && port.SourceCount == 0)
                Params.UnregisterInputParameter(port);

        for (var index = 0; index < required.Length; index++)
            if (!Params.Input.Any(port => port.Name == required[index]))
                Params.RegisterInputParam(CreateInput(required[index]), index);

        Params.OnParametersChanged();
        Attributes?.ExpireLayout();
    }

    private static IGH_Param CreateInput(string name)
    {
        IGH_Param port = name switch
        {
            Refine => Boolean("Refine", "Refine obstacle-adjacent boundary intervals in the 2D solvers."),
            Tolerance => Number("Intersect Tol", "Intersection tolerance in model units for rays, 2D boundaries and graph links."),
            Chord => Number("Chord Error", "Allowed midpoint-to-chord deviation in model units. Used only when Refine is on."),
            Angle => Number("Angle Limit", "Stop subdividing at this angle. Used only when Refine is on.", Math.PI / 180, true),
            Directed => Boolean("Directed", "Restrict outgoing graph links by the source observer's field of view and View Depth."),
            GraphDepth => new Param_Number { NickName = "Depth", Description = "Optional maximum length of a graph link in model units." },
            Focus => Boolean("Focus", "Center the Grasshopper canvas on the solver before running."),
            Interactive => Boolean("Interactive", "Defaults to True for responsive Visibility Graph progress. Set False for Study mode within one Grasshopper solution.", true),
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };
        port.Name = name;
        port.Access = GH_ParamAccess.item;
        port.Optional = true;
        return port;

        static Param_Boolean Boolean(string nickname, string description, bool defaultValue = false)
        {
            var input = new Param_Boolean { NickName = nickname, Description = description };
            input.PersistentData.Append(new GH_Boolean(defaultValue));
            return input;
        }

        static Param_Number Number(string nickname, string description, double value = 0.001, bool angle = false)
        {
            var input = new Param_Number { NickName = nickname, Description = description, AngleParameter = angle };
            input.PersistentData.Append(new GH_Number(value));
            return input;
        }
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p) =>
        p.AddParameter(new SolverOptionsParameter(), "Options", "Solver Options", "Connect to Options on Line of Sight, Isovist 2D, Isovist 3D, their Quick variants, or Visibility Graph.", GH_ParamAccess.item);

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var tolerance = 0.001;
        var refine = false;
        var chord = 0.001;
        var threshold = Math.PI / 180;
        var focus = false;
        var directed = false;
        var interactive = true;
        var graphDepth = 0.0;
        double? maxGraphDepth = null;
        var solvers = ConnectedSolvers();
        if (solvers.Any(solver => solver.Kind == FovKind.TwoDimensional)) Read(Refine, ref refine);
        if (solvers.Any(solver => solver.Kind is null))
        {
            Read(Directed, ref directed);
            if (Read(GraphDepth, ref graphDepth) >= 0)
                maxGraphDepth = graphDepth;
        }
        Read(Tolerance, ref tolerance);
        Read(Focus, ref focus);
        if (solvers.Any(solver => solver is VisibilityGraphComponent)) Read(Interactive, ref interactive);

        try
        {
            if (refine)
            {
                Read(Chord, ref chord);
                var angleIndex = Read(Angle, ref threshold);
                if (angleIndex >= 0) threshold = AngleInput.ToRadians(Params.Input[angleIndex], threshold);
            }
            var options = new SolverOptions(tolerance, refine, chord, threshold);
            da.SetData(0, new SolverOptionsGoo(options)
            {
                FocusOnRun = focus,
                GraphDirected = directed,
                GraphViewDepth = maxGraphDepth,
                GraphInteractive = interactive
            });
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }

        int Read<T>(string name, ref T value)
        {
            for (var index = 0; index < Params.Input.Count; index++)
                if (Params.Input[index].Name == name && da.GetData(index, ref value))
                    return index;
            return -1;
        }
    }

    public bool CanInsertParameter(GH_ParameterSide side, int index) => false;
    public bool CanRemoveParameter(GH_ParameterSide side, int index) => false;
    public IGH_Param CreateParameter(GH_ParameterSide side, int index) => null!;
    public bool DestroyParameter(GH_ParameterSide side, int index) => false;
    public void VariableParameterMaintenance() { }
}
