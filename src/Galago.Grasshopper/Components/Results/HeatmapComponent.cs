using Galago.Core.Display;
using Galago.Grasshopper.Parameters;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Components;

public sealed class HeatmapComponent()
    : GalagoComponent("Heatmap", "Heatmap", "Color all grids stored in Metric Data with a shared range.", "4 Results", "heatmap.png")
{
    public override Guid ComponentGuid => new("6B54861B-BE96-47E0-973E-B0191855CD7E");

    internal HeatmapData? PreviewMap { get; private set; }
    internal bool MultipleMaps { get; private set; }
    public override void CreateAttributes() => m_attributes = new HeatmapAttributes(this);

    protected override void BeforeSolveInstance()
    {
        base.BeforeSolveInstance();
        PreviewMap = null;
        MultipleMaps = false;
    }

    protected override void RegisterInputParams(GH_InputParamManager p)
    {
        p.AddParameter(new MetricDataParameter(), "Metric Data", "Data", "Connect Metric Data from a grid, path or surface observer result.", GH_ParamAccess.item);
        p.AddParameter(new HeatmapStyleParameter(), "Style", "Style", "Optional Heatmap Style. Automatic limits span all grids in each result.", GH_ParamAccess.item);
        p[1].Optional = true;
    }

    protected override void RegisterOutputParams(GH_OutputParamManager p)
    {
        p.AddParameter(new HeatmapParameter(), "Heatmap", "Heatmap", "One branch per grid. Connect to Deconstruct Heatmap for cells and legend.", GH_ParamAccess.tree);
        p.AddMeshParameter("Mesh", "Mesh", "Colored mesh at eye level per grid, excluding blocked and missing cells.", GH_ParamAccess.tree);
        p.AddGeometryParameter("Legend", "Legend", "Color swatches and text dots for the shared range of each result. Adjust them with Heatmap Style.", GH_ParamAccess.tree);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        MetricDataGoo? input = null;
        if (!da.GetData(0, ref input) || input?.Value is not { } data) return;
        if (data.Grids.Count == 0)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                "These results contain no heatmap cells. Use Grid Observer, Path Observer or Surface Observer in the scene.");
            return;
        }
        HeatmapStyleGoo? style = null;
        if (Params.Input[1].SourceCount > 0 && (!da.GetData(1, ref style) || style?.Value is null))
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a valid Heatmap Style or leave Style empty.");
            return;
        }

        try
        {
            var settings = style?.Value ?? new HeatmapStyle();
            var maps = HeatmapBuilder.Build(data, settings);
            var objects = new GH_Structure<HeatmapGoo>();
            var meshes = new GH_Structure<GH_Mesh>();
            var root = da.ParameterTargetPath(0).AppendElement(da.Iteration);
            for (var i = 0; i < maps.Count; i++)
            {
                var map = maps[i];
                var path = root.AppendElement(i);
                objects.Append(new HeatmapGoo(map), path);
                meshes.Append(new GH_Mesh(map.Mesh), path);
                if (map.MissingCellIndices.Count > 0)
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                        $"{map.GridId}: {map.MissingCellIndices.Count} cells missing values. See Deconstruct Heatmap.");
            }
            MultipleMaps |= PreviewMap is not null;
            PreviewMap ??= maps[0];
            da.SetDataTree(0, objects);
            da.SetDataTree(1, meshes);
            var legends = new GH_Structure<IGH_GeometricGoo>();
            foreach (var geometry in HeatmapLegend.Build(maps, settings))
                legends.Append(geometry, root);
            da.SetDataTree(2, legends);
        }
        catch (ArgumentException error)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
        }
    }
}
