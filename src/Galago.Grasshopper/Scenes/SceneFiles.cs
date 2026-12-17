using System.IO;
using System.Text;
using System.Text.Json;
using Galago.Core.Environment;

namespace Galago.Grasshopper.Scenes;

internal static class SceneFiles
{
    internal static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Galago");

    internal static string Write(GalagoEnvironment scene, string path, string units)
    {
        var name = scene.SceneName;
        if (name is "." or ".." || name.EndsWith('.') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Scene Name must be a single valid folder name.");
        var parent = string.IsNullOrWhiteSpace(path) ? DefaultFolder : path.Trim();
        if (!Path.IsPathFullyQualified(parent)) throw new ArgumentException("Choose an absolute folder for Path.");
        var folder = Path.Combine(Path.GetFullPath(parent), name);
        var file = Path.Combine(folder, "scene.json");
        var json = SceneJson.Serialize(scene, units);
        Directory.CreateDirectory(folder);
        if (File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("The scene subfolder must not be a link or junction.");

        var replace = File.Exists(file);
        if (replace) CheckSceneFile(file);

        var temp = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            File.Move(temp, file, replace);
        }
        finally { File.Delete(temp); }
        scene.ScenePath = folder;
        scene.Units = units;
        return file;
    }

    internal static void CheckSceneFile(string file)
    {
        if (File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Cannot replace a linked scene.json.");
        using var stream = File.OpenRead(file);
        using var existing = JsonDocument.Parse(stream);
        var root = existing.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("format", out var format) || format.GetString() != SceneJson.Format ||
            !root.TryGetProperty("version", out var version) || !SceneJson.SupportsVersion(version.GetInt32()))
            throw new IOException("Existing scene.json is not a supported Galago scene. Choose another Scene Name.");
    }

    internal static GalagoEnvironment Read(string input, string units)
    {
        var text = input.Trim().TrimStart('\uFEFF').TrimStart();
        if (text.StartsWith('{')) return SceneJson.Deserialize(text, units);
        if (!Path.IsPathFullyQualified(text)) throw new ArgumentException("Connect scene JSON text or an absolute scene.json path.");
        var path = Path.GetFullPath(text);
        if (Directory.Exists(path))
        {
            var directory = new DirectoryInfo(path);
            if (directory.Name.Equals("Results", StringComparison.OrdinalIgnoreCase) &&
                !File.Exists(Path.Combine(path, "scene.json")) && directory.Parent is { } project)
                path = project.FullName;
            path = Path.Combine(path, "scene.json");
        }
        else if (Path.GetFileName(path).Equals("results.json", StringComparison.OrdinalIgnoreCase))
            path = Path.Combine(Path.GetDirectoryName(path)!, "scene.json");

        if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a Galago scene file or a project or solver folder.");
        var folder = new DirectoryInfo(Path.GetDirectoryName(path)!);
        if (!File.Exists(path) && File.Exists(Path.Combine(folder.FullName, "results.json")))
            throw new FileNotFoundException("No scene snapshot for this run. Re-run the solver or select the original project folder.");
        var scene = SceneJson.Deserialize(File.ReadAllText(path), units);
        // Keep subsequent runs under the project, even when reading a solver snapshot.
        var inDataset = folder.Parent is { Name: "Results", Parent: not null } &&
            File.Exists(Path.Combine(folder.FullName, "results.json"));
        scene.ScenePath = inDataset ? folder.Parent!.Parent!.FullName : folder.FullName;
        scene.Units = units;
        return scene;
    }
}
