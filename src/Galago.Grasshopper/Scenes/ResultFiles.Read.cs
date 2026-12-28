using System.Globalization;
using System.Text;
using System.Text.Json;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Galago.Core.Results;
using Microsoft.VisualBasic.FileIO;
using Rhino.Geometry;

namespace Galago.Grasshopper.Scenes;

internal static partial class ResultFiles
{
    internal static IsovistResultSet Load(string folder, string solver)
    {
        if (!Path.IsPathFullyQualified(folder)) throw new IOException("Expected an absolute result folder.");
        lock (Gate)
        {
            using var stream = File.OpenRead(Path.Combine(folder, "results.json"));
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            if (TextAt(root, "format") != "Galago.Results" || root.GetProperty("version").GetInt32() != 1 ||
                TextAt(root, "solver") != solver)
                throw new JsonException("The saved dataset does not match this solver.");

            var observerData = root.GetProperty("observers").EnumerateArray().ToArray();
            var indices = observerData.Select((row, i) => (Id: TextAt(row, "observerId"), Index: i))
                .ToDictionary(item => item.Id, item => item.Index, StringComparer.Ordinal);
            var rows = observerData.Select(ReadObserver).ToArray();
            VisibilityGraphData? graph = null;
            if (root.GetProperty("graph") is { ValueKind: JsonValueKind.Object } graphData)
            {
                var directed = graphData.GetProperty("directed").GetBoolean();
                graph = VisibilityGraphData.FromOwnedAdjacency(directed, NumberAt(graphData, "viewDepth"),
                    ReadGraphLinks(folder, indices, directed));
            }
            else
            {
                using var csv = OpenTable(folder, "rays.csv", Rays, PreviousRays);
                while (csv.ReadFields() is { } fields)
                {
                    if (fields.Length is not (16 or 17)) throw new FormatException("Invalid visibility ray.");
                    var row = rows[indices[fields[0]]];
                    if (row.Rays.Count != int.Parse(fields[1], CultureInfo.InvariantCulture))
                        throw new FormatException("Visibility rays are out of order.");
                    row.Rays.Add(ReadRay(fields));
                }
                for (var i = 0; i < rows.Length; i++)
                    if (rows[i].RayCount != observerData[i].GetProperty("rayCount").GetInt32())
                        throw new FormatException("The saved ray count does not match the manifest.");
            }

            return new IsovistResultSet(rows, TextAt(root, "status"), Strings(root, "warnings"), Strings(root, "excludedObserverIds"))
            {
                RunId = root.TryGetProperty("runId", out var runId) && runId.ValueKind != JsonValueKind.Null ? runId.GetGuid() : null,
                Graph = graph,
                ExcludedEyes = root.GetProperty("excludedEyes").EnumerateArray().ToDictionary(
                    eye => TextAt(eye, "id"), eye => Point(eye.GetProperty("eye")), StringComparer.Ordinal),
                Grids = root.GetProperty("grids").EnumerateArray().Select(grid => new ResultGrid(
                    TextAt(grid, "gridId"), grid.GetProperty("cells").EnumerateArray().Select(ReadCell).ToArray(), Kind(grid))).ToArray()
            };
        }
    }

    private static int[][] ReadGraphLinks(string folder, Dictionary<string, int> indices, bool directed)
    {
        var links = Enumerable.Range(0, indices.Count).Select(_ => new List<int>()).ToArray();
        if (!TryReadCanonical())
        {
            foreach (var row in links) row.Clear();
            using var csv = OpenTable(folder, "edges.csv", GraphEdges);
            while (csv.ReadFields() is { } fields)
            {
                if (fields.Length != 3) throw new FormatException("Invalid visibility edge.");
                Add(fields[0], fields[1]);
            }
        }
        return links.Select(SortedDistinct).ToArray();

        void Add(string sourceId, string targetId)
        {
            var source = indices[sourceId];
            var target = indices[targetId];
            links[source].Add(target);
            if (!directed) links[target].Add(source);
        }

        bool TryReadCanonical()
        {
            // Galago writes two quoted IDs and a numeric field. Use the existing CSV reader for escaped or multiline IDs.
            if (indices.Keys.Any(id => id.AsSpan().IndexOfAny('"', '\r', '\n') >= 0)) return false;
            using var reader = new StreamReader(Path.Combine(folder, "edges.csv"), Encoding.UTF8, true, 65536);
            if (reader.ReadLine() != GraphEdges) return false;
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line[0] != '"') return false;
                var sourceEnd = line.IndexOf('"', 1);
                if (sourceEnd < 0 || sourceEnd + 3 >= line.Length || line[sourceEnd + 1] != ',' ||
                    line[sourceEnd + 2] != '"') return false;
                var targetStart = sourceEnd + 3;
                var targetEnd = line.IndexOf('"', targetStart);
                if (targetEnd < 0 || targetEnd + 1 >= line.Length || line[targetEnd + 1] != ',' ||
                    line.AsSpan(targetEnd + 2).IndexOfAny(',', '"') >= 0) return false;
                Add(line[1..sourceEnd], line[targetStart..targetEnd]);
            }
            return true;
        }
    }

    private static int[] SortedDistinct(List<int> links)
    {
        if (links.Count < 2) return links.ToArray();
        links.Sort();
        var count = 1;
        for (var index = 1; index < links.Count; index++)
            if (links[index] != links[count - 1]) links[count++] = links[index];
        var sorted = new int[count];
        links.CopyTo(0, sorted, 0, count);
        return sorted;
    }

    private static TextFieldParser OpenTable(string folder, string name, params string[] headers)
    {
        var csv = new TextFieldParser(Path.Combine(folder, name)) { TrimWhiteSpace = false };
        csv.SetDelimiters(",");
        if (headers.Contains(csv.ReadLine(), StringComparer.Ordinal)) return csv;
        csv.Dispose();
        throw new FormatException($"Invalid {name} header.");
    }

    private static IsovistResult ReadObserver(JsonElement row) => new(
        TextAt(row, "observerId"), row.GetProperty("observerSetId").GetString(),
        Point(row.GetProperty("position")), Point(row.GetProperty("eye")),
        Kind(row), NumberAt(row, "fovDepth"), NumberAt(row, "raySpacing"), row.GetProperty("fullTurn").GetBoolean(),
        DecodeAt<Curve>(row, "boundary"), null, TextAt(row, "status"), Strings(row, "warnings"))
    {
        BoundaryMesh = DecodeAt<Mesh>(row, "mesh"),
        Volume = NumberAt(row, "volume"),
        RefinementRayCount = row.GetProperty("refinementRayCount").GetInt32()
    };

    private static GridCell ReadCell(JsonElement cell) => new()
    {
        CellIndex = cell.GetProperty("cellIndex").GetInt32(),
        Row = cell.GetProperty("row").GetInt32(),
        Column = cell.GetProperty("column").GetInt32(),
        Center = Point(cell.GetProperty("center")),
        CornerPoints = cell.GetProperty("corners").EnumerateArray().Select(Point).ToArray(),
        ObserverId = TextAt(cell, "observerId"),
        EyeOffsetZ = cell.GetProperty("eyeOffsetZ").GetDouble(),
        PathDistance = NumberAt(cell, "pathDistance")
    };

    private static RayResult ReadRay(string[] fields)
    {
        var end = PointAt(5);
        var hit = bool.Parse(fields[9]);
        var passages = Array.Empty<RayPassage>();
        if (fields.Length == 17 && fields[16].Length > 0)
        {
            using var document = JsonDocument.Parse(fields[16]);
            passages = document.RootElement.EnumerateArray().Select(p => new RayPassage(
                TextAt(p, "ObstacleId"), TextAt(p, "ObstacleType"), p.GetProperty("PartIndex").GetInt32(),
                Point(p.GetProperty("point")), p.GetProperty("Distance").GetDouble(),
                p.GetProperty("Transmission").GetDouble())).ToArray();
        }
        return new RayResult
        {
            Ray = new Line(PointAt(2), end),
            EndPoint = end,
            Distance = Value(8),
            Hit = hit,
            HitPoint = fields[10].Length > 0 ? PointAt(10) : null,
            ObstacleId = fields[13].Length > 0 ? fields[13] : null,
            ObstacleType = fields[14].Length > 0 ? fields[14] : null,
            IsRefinement = bool.Parse(fields[15]),
            Passages = passages
        };

        Point3d PointAt(int i) => new(Value(i), Value(i + 1), Value(i + 2));
        double Value(int i) => double.Parse(fields[i], CultureInfo.InvariantCulture);
    }

    private static T? DecodeAt<T>(JsonElement row, string name) where T : GeometryBase =>
        row.GetProperty(name) is { ValueKind: JsonValueKind.Null } ? null :
            SceneJson.Decode(row.GetProperty(name)) as T ?? throw new JsonException($"Invalid {name} geometry.");

    private static string TextAt(JsonElement row, string name) =>
        row.GetProperty(name).GetString() ?? throw new JsonException($"Missing {name}.");
    private static double? NumberAt(JsonElement row, string name) =>
        row.GetProperty(name) is { ValueKind: JsonValueKind.Null } ? null : row.GetProperty(name).GetDouble();
    private static FovKind? Kind(JsonElement row) =>
        row.GetProperty("kind").GetString() is { } name ? Enum.Parse<FovKind>(name) : null;
    private static string[] Strings(JsonElement row, string name) =>
        row.GetProperty(name).Deserialize<string[]>() ?? [];
    private static Point3d Point(JsonElement data) => new(data[0].GetDouble(), data[1].GetDouble(), data[2].GetDouble());
}
