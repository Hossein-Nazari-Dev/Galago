using Galago.Grasshopper.Parameters;
using Galago.Core.Results;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino;

namespace Galago.Grasshopper.Components;

public sealed partial class ReadIsovistGeometryComponent()
    : GalagoComponent("Result Geometry", "Geometry", "Read isovist boundaries, rays, and visibility graph geometry.", "4 Results", "read_isovist_geometry.png")
{
    public override Guid ComponentGuid => new("7D82014B-0E0B-48B2-A155-95E3A36C6D2B");

    private bool previewMerged;
    private bool mergedRequested;

    public override void AddedToDocument(GH_Document document)
    {
        base.AddedToDocument(document);
        document.SolutionEnd += UpdateMergedAfterSolution;
    }

    public override void RemovedFromDocument(GH_Document document)
    {
        document.SolutionEnd -= UpdateMergedAfterSolution;
        base.RemovedFromDocument(document);
    }

    private bool WantsMergedBoundaries() =>
        previewMerged || Params.Output.Any(port => PortKind(port) == Output.Merged && port.Recipients.Count > 0);

    private void UpdateMergedAfterSolution(object sender, GH_SolutionEventArgs args)
    {
        if (OnPingDocument() is not { } document || !MergedDemandChanged()) return;
        // A newly connected recipient can solve without expiring this already-computed reader.
        document.ScheduleSolution(1, scheduled =>
        {
            if (OnPingDocument() != scheduled || !MergedDemandChanged()) return;
            mergedRequested = WantsMergedBoundaries();
            ExpireSolution(false);
        });
    }

    private bool MergedDemandChanged() =>
        !Locked && (requested & Output.Merged) != 0 && mergedRequested != WantsMergedBoundaries();

    protected override void AppendAdditionalComponentMenuItems(ToolStripDropDown menu)
    {
        base.AppendAdditionalComponentMenuItems(menu);
        Menu_AppendItem(menu, "Preview Merged Boundaries", (_, _) =>
        {
            RecordUndoEvent("Preview Merged Boundaries");
            previewMerged = !previewMerged;
            ExpireSolution(true);
        }, true, previewMerged);
    }

    public override bool Write(GH_IWriter writer)
    {
        writer.SetBoolean("PreviewMergedBoundaries", previewMerged);
        return base.Write(writer);
    }

    public override bool Read(GH_IReader reader)
    {
        previewMerged = false;
        reader.TryGetBoolean("PreviewMergedBoundaries", ref previewMerged);
        return base.Read(reader);
    }

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddParameter(new ResultsParameter(), "Results", "Results", "Stored results from any Galago solver.", GH_ParamAccess.item);
        pManager.AddParameter(new ResultFilterParameter(), "Filter", "Filter", "Optional shared filter from Apply Filter.", GH_ParamAccess.item);
        pManager[1].Optional = true;
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        object? resultObject = null;
        if (!da.GetData(0, ref resultObject) || GrasshopperValue.Unwrap(resultObject) is not IsovistResultSet resultSet)
        {
            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect Results from any Galago solver.");
            return;
        }

        if (!ApplyFilterComponent.TryReadFilter(this, da, 1, resultSet, out var filter)) return;
        requested |= OutputsFor(resultSet);
        var indices = Params.Output.Select((port, index) => (Kind: PortKind(port), Index: index))
            .ToDictionary(item => item.Kind, item => item.Index);

        void List(Output output, System.Collections.IEnumerable values)
        {
            if (indices.TryGetValue(output, out var index)) da.SetDataList(index, values);
        }

        void Tree(Output output, IGH_Structure values)
        {
            if (indices.TryGetValue(output, out var index)) da.SetDataTree(index, values);
        }

        var included = resultSet.Results.Select((row, index) => (Row: row, Index: index))
            .Where(item => filter?.IncludesObserver(item.Row.ObserverId) ?? true).ToArray();
        var rows = included.Select(item => item.Row).ToArray();
        List(Output.ObserverIds, rows.Select(row => row.ObserverId));
        if (resultSet.Graph is { } graph)
        {
            var edges = new GH_Structure<GH_Line>();
            var targets = new GH_Structure<GH_String>();
            var indicesByNode = included.Select((item, index) => (item.Index, Branch: index))
                .ToDictionary(item => item.Index, item => item.Branch);
            var previousSource = -1;
            GH_Path? path = null;
            foreach (var (source, target) in graph.Edges())
            {
                if (!indicesByNode.TryGetValue(source, out var branch) || !indicesByNode.ContainsKey(target))
                    continue;
                if (source != previousSource)
                {
                    previousSource = source;
                    path = new GH_Path(branch);
                }
                var destination = resultSet.Results[target];
                edges.Append(new GH_Line(new Rhino.Geometry.Line(resultSet.Results[source].Eye, destination.Eye)), path);
                targets.Append(new GH_String(destination.ObserverId), path);
            }
            List(Output.GraphNodes, rows.Select(result => result.Eye));
            Tree(Output.GraphEdges, edges);
            Tree(Output.GraphTargets, targets);
            return;
        }

        var meshes = new GH_Structure<GH_Mesh>();
        var rays = new GH_Structure<GH_Line>();
        var hitRays = new GH_Structure<GH_Line>();
        var endPoints = new GH_Structure<GH_Point>();
        var hitPoints = new GH_Structure<GH_Point>();
        var hitFlags = new GH_Structure<GH_Boolean>();
        var obstacleIds = new GH_Structure<GH_String>();
        var obstacleTypes = new GH_Structure<GH_String>();
        var opaquePoints = new GH_Structure<GH_Point>();
        var transparentPoints = new GH_Structure<GH_Point>();
        var plantPoints = new GH_Structure<GH_Point>();

        for (var resultIndex = 0; resultIndex < rows.Length; resultIndex++)
        {
            var result = rows[resultIndex];
            var path = new GH_Path(resultIndex);
            opaquePoints.EnsurePath(path);
            transparentPoints.EnsurePath(path);
            plantPoints.EnsurePath(path);
            if (result.BoundaryMesh is { } mesh)
                meshes.Append(new GH_Mesh(mesh), path);

            foreach (var ray in result.Rays)
            {
                if (filter?.FiltersContacts == true && !filter.MatchesRay(ray)) continue;
                var stopMatches = filter?.MatchesStop(ray) ?? ray.Hit;
                var line = new GH_Line(ray.Ray);
                rays.Append(line, path);
                endPoints.Append(new GH_Point(ray.EndPoint), path);
                hitFlags.Append(new GH_Boolean(stopMatches), path);
                obstacleIds.Append(new GH_String(stopMatches ? ray.ObstacleId ?? "" : ""), path);
                obstacleTypes.Append(new GH_String(stopMatches ? ray.ObstacleType ?? "" : ""), path);

                foreach (var passage in ray.Passages)
                {
                    if (filter?.FiltersContacts == true && !filter.MatchesPassage(passage)) continue;
                    if (passage.ObstacleType == "tree")
                        plantPoints.Append(new GH_Point(passage.Point), path);
                    else if (passage.Transmission == 1)
                        transparentPoints.Append(new GH_Point(passage.Point), path);
                }

                if (!stopMatches)
                    continue;

                hitRays.Append(line, path);
                if (ray.HitPoint is { } hitPoint)
                {
                    var point = new GH_Point(hitPoint);
                    hitPoints.Append(point, path);
                    (ray.ObstacleType == "tree" ? plantPoints : opaquePoints).Append(point, path);
                }
            }
        }

        var boundaries = rows.Where(row => row.Boundary is not null).Select(row => row.Boundary!).ToArray();
        List(Output.Boundaries, boundaries);
        Tree(Output.Rays, rays);
        Tree(Output.HitRays, hitRays);
        Tree(Output.EndPoints, endPoints);
        Tree(Output.HitPoints, hitPoints);
        Tree(Output.HitFlags, hitFlags);
        Tree(Output.ObstacleIds, obstacleIds);
        Tree(Output.ObstacleTypes, obstacleTypes);
        Tree(Output.Meshes, meshes);
        Tree(Output.Opaque, opaquePoints);
        Tree(Output.Transparent, transparentPoints);
        Tree(Output.Plant, plantPoints);

        if (boundaries.Length == 0 || !indices.ContainsKey(Output.Merged) || !WantsMergedBoundaries()) return;
        var tolerance = RhinoDoc.ActiveDoc?.ModelAbsoluteTolerance ?? 0.001;
        var merged = IsovistBoundaryUnion.Merge(rows, tolerance, out var failedElevations);
        if (failedElevations.Count > 0)
            AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                $"Could not merge boundaries at {failedElevations.Count} eye elevation(s). See Isovist Boundaries for individual curves.");
        List(Output.Merged, merged);
    }
}
