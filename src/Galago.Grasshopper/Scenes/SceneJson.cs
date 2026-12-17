using System.Text.Json;
using System.Text.Json.Serialization;
using Galago.Core.Environment;
using Galago.Core.Fov;
using Galago.Core.Observers;
using Galago.Core.Obstacles;
using Rhino.FileIO;
using Rhino.Geometry;
using Rhino.Runtime;

namespace Galago.Grasshopper.Scenes;

internal static class SceneJson
{
    internal const string Format = "Galago.Scene";
    internal const int Version = 1;
    internal const int OpticalVersion = 2;
    internal const int CellObserverVersion = 3;
    internal static bool SupportsVersion(int version) => version is Version or OpticalVersion or CellObserverVersion;
    private static readonly JsonSerializerOptions Settings = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };

    private sealed record Document(string Format, int Version, string SceneName, string Units,
        Source[] Sources, Block[] Obstacles, SceneOptions? SceneOptions = null);
    private sealed record Block(string Id, string Type, JsonElement? Geometry = null,
        JsonElement[]? Opaque = null, JsonElement[]? Transparent = null, double? Porosity = null);
    private sealed record Source(string Type, string Id, double EyeOffsetZ, View View,
        double[]? BasePoint = null, double? GridSpacing = null, JsonElement? Boundary = null,
        double? RibbonWidth = null, bool? FollowPath = null, JsonElement? SurfaceMesh = null);
    private sealed record View(string Type, double ViewDepth, double RaySpacing, double[] Direction,
        double? Angle = null, double[]? Up = null, double[]? Limits = null);

    internal static string Serialize(GalagoEnvironment scene, string units)
    {
        if (scene.ObserverSources.Count == 0) throw new ArgumentException("Scene needs at least one source.");
        var sources = scene.ObserverSources.Select(source => source switch
        {
            GridObserver grid => new Source("grid", grid.GridId, grid.EyeHeight, Capture(grid.SampledFov),
                GridSpacing: grid.Spacing, Boundary: Encode(grid.Boundary)),
            PathObserver path => new Source("path", path.GridId, path.EyeHeight, Capture(path.SampledFov),
                GridSpacing: path.Spacing, Boundary: Encode(path.Path), RibbonWidth: path.Width, FollowPath: path.FollowPath),
            SurfaceObserver surface => new Source("surface", surface.GridId, surface.EyeHeight, Capture(surface.SampledFov),
                SurfaceMesh: Encode(surface.Mesh)),
            PointObserver point => new Source("point", point.ObserverId, point.EyeHeight, Capture(point.SampledFov),
                [point.Position.X, point.Position.Y, point.Position.Z]),
            _ => throw new ArgumentException("Unsupported observer source.")
        }).ToArray();
        var blocks = scene.Obstacles.Select(o => o is BuildingAssembly
            ? new Block(o.ObstacleId, o.ObstacleType,
                Opaque: o.Parts.Where(p => p.Transmission == 0).Select(p => Encode(p.Geometry)).ToArray(),
                Transparent: o.Parts.Where(p => p.Transmission == 1).Select(p => Encode(p.Geometry)).ToArray())
            : new Block(o.ObstacleId, o.ObstacleType, Encode(o.Geometry),
                Porosity: o.Parts[0].Transmission > 0 ? o.Parts[0].Transmission * 100 : null)).ToArray();
        var version = sources.Any(source => source.Type is "path" or "surface") ? CellObserverVersion
            : blocks.Any(b => b.Geometry is null || b.Porosity is not null) ? OpticalVersion : Version;
        return JsonSerializer.Serialize(new Document(Format, version, scene.SceneName, units, sources, blocks, scene.Options), Settings);
    }

    internal static GalagoEnvironment Deserialize(string json, string units)
    {
        var doc = JsonSerializer.Deserialize<Document>(json, Settings);
        if (doc is null || doc.Format != Format || !SupportsVersion(doc.Version))
            throw new JsonException("Unsupported Galago scene format or version.");
        if (string.IsNullOrWhiteSpace(doc.SceneName) || doc.Sources is not { Length: > 0 } || doc.Obstacles is null)
            throw new JsonException("Scene name, sources and obstacles are required.");
        if (doc.Units != units)
            throw new JsonException($"Scene units are {doc.Units}. Open a Rhino document in those units before reading.");
        return new GalagoEnvironment(doc.Sources.Select(source => Restore(source, doc.Version)), doc.Obstacles.Select(block => RestoreBlock(block, doc.Version)),
            doc.SceneName, doc.SceneOptions);
    }

    private static View Capture(SampledFov? sample)
    {
        if (sample is null) throw new ArgumentException("Each observer needs a Sampled FOV.");
        var depth = sample.Fov.Depth;
        var spacing = sample.RaySpacing;
        static double[] XYZ(Vector3d v) => [v.X, v.Y, v.Z];
        return sample.Fov switch
        {
            Fov1D ray => new View("single", depth, spacing, XYZ(ray.Direction)),
            Fov2D plan => new View("horizontal", depth, spacing, [Math.Cos(plan.Heading), Math.Sin(plan.Heading), 0], plan.Angle),
            ConePov cone => new View("cone", depth, spacing, XYZ(cone.Direction), cone.HalfAngle),
            SpatialPov s => new View("spatial", depth, spacing, XYZ(s.Direction), Up: XYZ(s.UpDirection),
                Limits: [-s.Limits.MinAzimuth, s.Limits.MaxAzimuth, -s.Limits.MinElevation, s.Limits.MaxElevation]),
            _ => throw new ArgumentException("Unsupported field of view.")
        };
    }

    private static object Restore(Source source, int version)
    {
        if (source is null || string.IsNullOrWhiteSpace(source.Id) || source.View is not { } v)
            throw new JsonException("Missing observer ID or field of view.");
        if (v.Direction is not [var x, var y, var z]) throw new JsonException("Expected a three-component direction.");
        var axis = new Vector3d(x, y, z);
        IFov fov = v.Type switch
        {
            "single" => new Fov1D(axis, v.ViewDepth),
            "horizontal" when v.Angle is double sweep => new Fov2D(sweep, v.ViewDepth, axis),
            "cone" when v.Angle is double half => new ConePov(half, v.ViewDepth, axis),
            "spatial" when v.Up is [var a, var b, var c] && v.Limits is [var left, var right, var down, var up]
                => new SpatialPov(new AngularLimits(left, right, down, up), v.ViewDepth, axis, new Vector3d(a,b,c)),
            _ => throw new JsonException($"Invalid field of view on {source.Id}.")
        };
        var sampled = FovSampler.Sample(fov, v.RaySpacing);
        return source.Type switch
        {
            "point" when source.BasePoint is [var px, var py, var pz]
                => new PointObserver(new Point3d(px, py, pz), source.EyeOffsetZ, sampled, source.Id),
            "grid" when source.GridSpacing is double spacing && source.Boundary is JsonElement boundary
                => new GridObserver(Decode(boundary) as Curve ?? throw new JsonException("Expected a grid curve."),
                    spacing, source.EyeOffsetZ, sampled, source.Id),
            "path" when version >= CellObserverVersion && source is { GridSpacing: double step, Boundary: JsonElement curve, RibbonWidth: double width }
                => new PathObserver(Decode(curve) as Curve ?? throw new JsonException("Expected a path curve."),
                    step, width, source.EyeOffsetZ, sampled, source.FollowPath ?? true, source.Id),
            "surface" when version >= CellObserverVersion && source.SurfaceMesh is JsonElement mesh
                => new SurfaceObserver(Decode(mesh) as Mesh ?? throw new JsonException("Expected a surface mesh."),
                    source.EyeOffsetZ, sampled, source.Id),
            _ => throw new JsonException($"Invalid observer source {source.Id}.")
        };
    }

    private static Obstacle RestoreBlock(Block block, int version)
    {
        if (block is null || string.IsNullOrWhiteSpace(block.Id) || string.IsNullOrWhiteSpace(block.Type))
            throw new JsonException("Missing obstacle ID or type.");
        if (version >= OpticalVersion && block is { Type: "building", Geometry: null, Opaque: not null, Transparent: not null, Porosity: null })
            return new BuildingAssembly(block.Opaque.Select(Decode), block.Transparent.Select(Decode), block.Id);
        if (block.Geometry is not { } geometry || block.Opaque is not null || block.Transparent is not null)
            throw new JsonException($"Invalid geometry grouping for obstacle '{block.Id}'.");
        if (block.Porosity is not { } porosity)
            return new Obstacle(Decode(geometry), block.Id, block.Type);
        if (version >= OpticalVersion && block.Type == "tree")
            return new TreeObstacle(Decode(geometry), block.Id, porosity);
        throw new JsonException($"Invalid porosity for obstacle '{block.Id}'.");
    }

    internal static JsonElement Encode(GeometryBase geometry)
    {
        var options = new SerializationOptions { WriteUserData = false, WriteRenderMeshes = false, WriteAnalysisMeshes = false };
        return JsonSerializer.Deserialize<JsonElement>(geometry.ToJSON(options));
    }

    internal static GeometryBase Decode(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object || CommonObject.FromJSON(data.GetRawText()) is not GeometryBase geometry ||
            !geometry.IsValid) throw new JsonException("Invalid embedded Rhino geometry.");
        return geometry;
    }
}
