using System.Globalization;
using System.Text;
using System.Text.Json;
using Galago.Core.Environment;
using Galago.Core.Metrics;
using Galago.Core.Results;
using Galago.Core.Solvers;
using Rhino.Geometry;

namespace Galago.Grasshopper.Scenes;

internal static partial class ResultFiles
{
    private const string PreviousMetrics = "observer_id,observer_set_id,status,eye_x,eye_y,eye_z,area,perimeter,volume,min_distance,mean_distance,max_distance,radial_spread,circularity,inverse_circularity,drift_magnitude,drift_angle_world_x_deg,convex_deficiency,area_moment_elongation,ray_count,hit_count,miss_count,hit_ratio,building_hit_count,tree_hit_count,refinement_ray_count";
    private const string PreviousRays = "observer_id,ray_index,start_x,start_y,start_z,end_x,end_y,end_z,distance,hit,hit_x,hit_y,hit_z,obstacle_id,obstacle_type,is_refinement";
    private const string Metrics = PreviousMetrics + ",building_blockage_ratio,tree_blockage_ratio";
    private const string Rays = PreviousRays + ",passages";
    private const string GraphMetrics = "observer_id,observer_set_id,eye_x,eye_y,eye_z,connectivity";
    private const string GraphEdges = "source_id,target_id,distance";
    private static readonly object Gate = new();

    internal static string CreateFolder(string root, string solver)
    {
        if (!Path.IsPathFullyQualified(root.Trim())) throw new ArgumentException("Path must be an absolute folder.");
        if (solver is "." or ".." || solver.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Invalid solver folder.");
        var folder = Path.GetFullPath(root.Trim());
        foreach (var part in new[] { "", "Results", solver })
        {
            folder = Path.Combine(folder, part);
            if (Directory.CreateDirectory(folder).Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Result folders cannot be links or junctions.");
        }
        return folder;
    }

    internal static void Save(string folder, GalagoEnvironment scene, string solver, SolverOptions options, IsovistResultSet set)
    {
        lock (Gate)
        {
            var files = new[] { "metrics.csv", set.Graph is null ? "rays.csv" : "edges.csv", "scene.json", "results.json" };

            var temp = Path.Combine(folder, ".galago-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            var published = new Stack<string>();
            try
            {
                foreach (var name in files)
                {
                    var path = Path.Combine(folder, name);
                    if (!File.Exists(path)) continue;
                    if (name == "scene.json")
                    {
                        SceneFiles.CheckSceneFile(path);
                        continue;
                    }
                    if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                        throw new IOException($"Cannot replace a linked {name}.");
                    using var reader = File.OpenText(path);
                    if (name.EndsWith(".csv", StringComparison.Ordinal))
                    {
                        var header = reader.ReadLine();
                        var supported = name switch
                        {
                            "metrics.csv" => set.Graph is null ? header is Metrics or PreviousMetrics : header == GraphMetrics,
                            "rays.csv" => header is Rays or PreviousRays,
                            _ => header == GraphEdges
                        };
                        if (!supported) throw new IOException($"Existing {name} is not a supported Galago output.");
                        continue;
                    }
                    const string prefix = "{\"format\":\"Galago.Results\",\"version\":1,";
                    var buffer = new char[prefix.Length];
                    if (reader.ReadBlock(buffer, 0, buffer.Length) != buffer.Length || !buffer.AsSpan().SequenceEqual(prefix))
                        throw new IOException($"Existing {name} is not a supported Galago output.");
                }
                var units = scene.Units ?? throw new InvalidOperationException("Scene units are required for export.");
                File.WriteAllText(Path.Combine(temp, "scene.json"), SceneJson.Serialize(scene, units));
                WriteTables(temp, set);
                WriteJson(Path.Combine(temp, "results.json"), scene, solver, options, set);
                foreach (var name in files)
                {
                    var path = Path.Combine(folder, name);
                    var source = Path.Combine(temp, name);
                    if (File.Exists(path)) File.Replace(source, path, source + ".bak");
                    else File.Move(source, path);
                    published.Push(name);
                }
            }
            catch
            {
                while (published.TryPop(out var name))
                {
                    var backup = Path.Combine(temp, name + ".bak");
                    var path = Path.Combine(folder, name);
                    if (File.Exists(backup)) File.Move(backup, path, true);
                    else File.Delete(path);
                }
                throw;
            }
            finally
            {
                foreach (var name in files)
                {
                    File.Delete(Path.Combine(temp, name));
                    if (published.Count == files.Length) File.Delete(Path.Combine(temp, name + ".bak"));
                }
                if (!Directory.EnumerateFileSystemEntries(temp).Any()) Directory.Delete(temp);
            }
        }
    }

    private static string Text(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    private static string N(double? value) => value is double d && double.IsFinite(d)
        ? d.ToString("R", CultureInfo.InvariantCulture) : "";

    private static void WriteTables(string folder, IsovistResultSet set)
    {
        using var metrics = new StreamWriter(Path.Combine(folder, "metrics.csv"), false, Encoding.UTF8);
        if (set.Graph is { } graph)
        {
            metrics.WriteLine(GraphMetrics);
            var connectivity = graph.Measure("connectivity");
            for (var index = 0; index < set.Count; index++)
            {
                var row = set.Results[index];
                metrics.WriteLine(string.Join(",", Text(row.ObserverId), Text(row.ObserverSetId),
                    N(row.Eye.X), N(row.Eye.Y), N(row.Eye.Z), N(connectivity[index])));
            }
            using var edges = new StreamWriter(Path.Combine(folder, "edges.csv"), false, Encoding.UTF8, 65536);
            edges.WriteLine(GraphEdges);
            foreach (var (source, target) in graph.Edges())
            {
                var from = set.Results[source];
                var to = set.Results[target];
                edges.WriteLine($"{Text(from.ObserverId)},{Text(to.ObserverId)},{N(from.Eye.DistanceTo(to.Eye))}");
            }
            return;
        }
        using var rays = new StreamWriter(Path.Combine(folder, "rays.csv"), false, Encoding.UTF8, 65536);
        metrics.WriteLine(Metrics);
        rays.WriteLine(Rays);
        foreach (var row in set.Results)
        {
            var id = Text(row.ObserverId);
            var m = new IsovistMetrics(row, Vector3d.XAxis);
            var eye = row.Eye;
            metrics.WriteLine(string.Join(",", id, Text(row.ObserverSetId), Text(row.Status),
                N(eye.X), N(eye.Y), N(eye.Z), N(m.Area), N(m.Perimeter), N(row.Volume),
                N(m.MinDistance), N(m.MeanDistance), N(m.MaxDistance), N(m.RadialSpread),
                N(m.Circularity), N(m.InverseCircularity), N(m.DriftMagnitude), N(m.DriftAngle),
                N(m.ConvexDeficiency), N(m.AreaMomentElongation), N(m.RayCount), N(m.HitCount),
                N(m.MissCount), N(m.HitRatio), N(m.BuildingHitCount), N(m.TreeHitCount), N(row.RefinementRayCount),
                N(m.BuildingBlockageRatio), N(m.TreeBlockageRatio)));
            for (int i = 0; i < row.Rays.Count; i++)
            {
                var ray = row.Rays[i];
                var end = ray.EndPoint;
                var hit = ray.HitPoint;
                var passages = ray.Passages.Count == 0 ? "" : JsonSerializer.Serialize(ray.Passages.Select(p =>
                    new { p.ObstacleId, p.ObstacleType, p.PartIndex, p.Distance, p.Transmission, point = new[] { p.Point.X, p.Point.Y, p.Point.Z } }));
                rays.WriteLine($"{id},{i},{N(eye.X)},{N(eye.Y)},{N(eye.Z)},{N(end.X)},{N(end.Y)},{N(end.Z)},{N(ray.Distance)},{ray.Hit},{N(hit?.X)},{N(hit?.Y)},{N(hit?.Z)},{Text(ray.ObstacleId)},{Text(ray.ObstacleType)},{ray.IsRefinement},{Text(passages)}");
            }
        }
    }

    private static double[] XYZ(Point3d p) => [p.X, p.Y, p.Z];

    private static void WriteJson(string path, GalagoEnvironment scene, string solver, SolverOptions options, IsovistResultSet set)
    {
        using var stream = File.Create(path);
        JsonSerializer.Serialize(stream, new
        {
            format = "Galago.Results", version = 1, solver, set.RunId, scene.SceneName, scene.Units, options,
            savedUtc = DateTimeOffset.UtcNow, sceneFile = "scene.json", metrics = "metrics.csv",
            rays = set.Graph is null ? "rays.csv" : null,
            graph = set.Graph is { } graph ? new { graph.Directed, graph.ViewDepth, edges = "edges.csv" } : null,
            set.Status, set.Warnings, set.ExcludedObserverIds,
            excludedEyes = set.ExcludedEyes.Select(e => new { id = e.Key, eye = XYZ(e.Value) }),
            blockedCells = set.Grids.SelectMany(g => g.Cells
                .Where(c => set.ExcludedObserverIds.Contains(c.ObserverId))
                .Select(c => new { g.GridId, c.CellIndex })),
            grids = set.Grids.Select(g => new
            {
                g.GridId, kind = g.Kind?.ToString(),
                cells = g.Cells.Select(c => new { c.CellIndex, c.Row, c.Column, center = XYZ(c.Center),
                    corners = c.CornerPoints.Select(XYZ), c.ObserverId, c.EyeOffsetZ, c.PathDistance })
            }),
            observers = set.Results.Select(r => new
            {
                r.ObserverId, r.ObserverSetId, position = XYZ(r.Position), eye = XYZ(r.Eye),
                kind = r.FovKind?.ToString(), r.FovDepth, r.RaySpacing, r.FullTurn,
                r.RayCount, r.RefinementRayCount, r.Volume, r.Status, r.Warnings,
                boundary = r.Boundary is null ? (JsonElement?)null : SceneJson.Encode(r.Boundary),
                mesh = r.BoundaryMesh is null ? (JsonElement?)null : SceneJson.Encode(r.BoundaryMesh)
            })
        }, JsonOptions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
}
