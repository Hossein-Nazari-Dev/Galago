using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Galago.Grasshopper.Components;

public sealed partial class PreviewComponent()
    : GalagoComponent("Preview", "Preview", "Display viewing geometry without running a solver.", "Utilities", "preview.png")
{
    public override Guid ComponentGuid => new("C5B266EF-C78C-4428-BD06-6CE9645C3351");

    protected override void RegisterInputParams(GH_InputParamManager p) =>
        p.AddGenericParameter("Source", "Source", "Connect a FOV, sampled FOV, observer source or scene. Direct FOV previews use world origin.", GH_ParamAccess.item);

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        var port = CreateOutput(Output.Boundary);
        p.AddParameter(port, port.Name, port.NickName, port.Description, port.Access);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? input = null;
        if (!da.GetData(0, ref input)) return;
        var source = GrasshopperValue.Unwrap(input);
        var outputs = OutputsFor(source);
        if (outputs == 0)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                "Connect a FOV, sampled FOV, observer source or scene.");
            return;
        }

        requested |= outputs;
        if ((available & outputs) != outputs) return;

        var boundaries = new GH_Structure<GH_Curve>();
        var rays = new GH_Structure<GH_Line>();
        var eyes = new GH_Structure<GH_Point>();
        var meshes = new GH_Structure<GH_Mesh>();
        var obstacles = new GH_Structure<IGH_GeometricGoo>();
        var missing = 0;
        var index = 0;

        void View(IFov fov, SampledFov? sampled, Point3d origin, GH_Path path)
        {
            foreach (var curve in PovPreviewGeometry.Create(fov, origin))
                boundaries.Append(new GH_Curve(curve), path);
            if (sampled is null) return;
            foreach (var ray in PovPreviewGeometry.SampledRays(sampled, origin))
                rays.Append(new GH_Line(ray), path);
        }

        void Observer(IObserver observer, IReadOnlySet<string>? excluded = null)
        {
            var path = new GH_Path(index++);
            if (excluded?.Contains(observer.ObserverId) == true) return;
            eyes.Append(new GH_Point(observer.Eye), path);
            if (observer.SampledFov is { } sampled)
                View(sampled.Fov, sampled, observer.Eye, path);
            else missing++;
        }

        void Grid(ICellObserverSource grid, int gridIndex, IReadOnlySet<string>? excluded = null)
        {
            meshes.Append(new GH_Mesh(ObserverCellMesh.Create(grid.Cells, excluded)), new GH_Path(gridIndex));
            foreach (var observer in grid.Observers) Observer(observer, excluded);
        }

        switch (source)
        {
            case IFov fov:
                View(fov, null, Point3d.Origin, new GH_Path(0));
                break;
            case SampledFov sampled:
                View(sampled.Fov, sampled, Point3d.Origin, new GH_Path(0));
                break;
            case IObserver point:
                Observer(point);
                break;
            case ICellObserverSource grid:
                Grid(grid, 0);
                break;
            case GalagoEnvironment scene:
                var gridIndex = 0;
                foreach (var item in scene.ObserverSources)
                {
                    if (item is ICellObserverSource group) Grid(group, gridIndex++, scene.ExcludedObserverIds);
                    else if (item is IObserver single) Observer(single, scene.ExcludedObserverIds);
                }
                for (var i = 0; i < scene.Obstacles.Count; i++)
                foreach (var part in scene.Obstacles[i].Parts)
                    obstacles.Append(GH_Convert.ToGeometricGoo(part.Geometry), new GH_Path(i));
                break;
        }

        if (missing > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"{missing} observer(s) have no sampled field of view.");

        for (var i = 0; i < Params.Output.Count; i++)
        {
            switch (PortKind(Params.Output[i]))
            {
                case Output.Boundary: da.SetDataTree(i, boundaries); break;
                case Output.Rays: da.SetDataTree(i, rays); break;
                case Output.Eyes: da.SetDataTree(i, eyes); break;
                case Output.Grid: da.SetDataTree(i, meshes); break;
                case Output.Obstacles: da.SetDataTree(i, obstacles); break;
            }
        }
    }
}
