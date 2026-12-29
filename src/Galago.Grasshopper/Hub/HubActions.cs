using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Forms;
using Grasshopper.Kernel;

namespace Galago.Grasshopper.Hub;

internal static class HubActions
{
    internal sealed record SampleCheck(IReadOnlyList<(string Title, string FileName)> MissingSamples, string? Error = null);

    private const string Repository = "Hossein-Nazari-Dev/Galago";
    private const string ProjectUrl = "https://nexonest.com/projects-pages/galago.html";
    private const string WikiUrl = "https://nexonest.com/galago-wiki.html";
    private const string SampleRepositoryPath = "artifacts/Galago/samples";
    private const string SampleDownloadUrl = "https://raw.githubusercontent.com/" + Repository + "/main/" + SampleRepositoryPath + "/";
    private const string SampleListUrl = "https://api.github.com/repos/" + Repository + "/contents/" + SampleRepositoryPath + "?ref=main";
    private static readonly char[] InvalidSampleFileNameCharacters = Path.GetInvalidFileNameChars();

    private static readonly (string Title, string FileName)[] DefaultSampleFiles =
    [
        ("Line of Sight", "line-of-sight.gh"),
        ("Visibility Graph", "visibility-graph.gh")
    ];
    private static readonly HttpClient SampleClient = new()
    {
        MaxResponseContentBufferSize = 4 * 1024 * 1024
    };

    internal static IReadOnlyList<(string Title, string FileName)> SampleFiles { get; private set; } = DefaultSampleFiles;
    internal static string UserSampleDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Galago", "samples");

    internal static void OpenProjectPage() => Open(ProjectUrl);
    internal static void OpenWiki() => Open(WikiUrl);
    internal static void OpenWikiSection(string anchor) => Open(WikiUrl + "#" + anchor);

    internal static string? GetInstalledSampleDirectory(IGH_DocumentObject owner)
    {
        var location = global::Grasshopper.Instances.ComponentServer.FindAssemblyByObject(owner)?.Location;
        if (string.IsNullOrEmpty(location)) location = typeof(HubActions).Assembly.Location;
        if (Path.GetDirectoryName(location) is not { Length: > 0 } directory) return null;

        return Path.Combine(directory, "samples");
    }

    internal static void OpenSampleDirectory(string directory) =>
        Open(directory, "Could not open the sample folder.");

    internal static async Task DownloadSampleAsync(string fileName, string? sampleDirectory)
    {
        var extension = Path.GetExtension(fileName);
        using var dialog = new SaveFileDialog
        {
            Title = "Save Grasshopper sample",
            FileName = fileName,
            InitialDirectory = sampleDirectory ?? "",
            Filter = $"Grasshopper definition (*{extension})|*{extension}",
            DefaultExt = extension.TrimStart('.')
        };
        if (dialog.ShowDialog(global::Grasshopper.Instances.DocumentEditor) != DialogResult.OK) return;

        try { await SaveSampleAsync(SampleClient, fileName, dialog.FileName, overwrite: true); }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            Show($"Could not save {fileName}.\n{error.Message}");
        }
    }

    private static async Task SaveSampleAsync(HttpClient client, string fileName, string destination, bool overwrite)
    {
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var ownsTemporary = false;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            using var response = await client.GetAsync(SampleDownloadUrl + Uri.EscapeDataString(fileName),
                HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 64 * 1024, FileOptions.Asynchronous))
            {
                ownsTemporary = true;
                await response.Content.CopyToAsync(file, timeout.Token).ConfigureAwait(false);
                if (file.Length == 0) throw new IOException("The downloaded sample is empty.");
            }
            File.Move(temporary, destination, overwrite);
            ownsTemporary = false;
        }
        finally
        {
            try { if (ownsTemporary) File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    internal static Task<SampleCheck> CheckForUpdatesAsync(string? installedDirectory) =>
        CheckSampleFilesAsync(SampleClient, installedDirectory, UserSampleDirectory);

    internal static Task<string> DownloadSamplesAsync(SampleCheck check, string? installedDirectory) =>
        DownloadMissingSamplesAsync(SampleClient, check.MissingSamples, installedDirectory, UserSampleDirectory);

    private static async Task<SampleCheck> CheckSampleFilesAsync(HttpClient client, string? installedDirectory, string userDirectory)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var request = new HttpRequestMessage(HttpMethod.Get, SampleListUrl);
            request.Headers.UserAgent.ParseAdd("Galago-HUB");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await client.SendAsync(request, timeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            SampleFiles = ParseSampleFiles(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            return new SampleCheck([], "Could not check for updates");
        }

        return new SampleCheck(FindMissingSamples(SampleFiles, installedDirectory, userDirectory));
    }

    private static async Task<string> DownloadMissingSamplesAsync(HttpClient client,
        IReadOnlyList<(string Title, string FileName)> samples, string? installedDirectory, string userDirectory)
    {
        var missing = FindMissingSamples(samples, installedDirectory, userDirectory);
        if (missing.Length == 0) return "No new sample files";

        var directory = CanWriteSamples(installedDirectory) ? installedDirectory
            : CanWriteSamples(userDirectory) ? userDirectory : null;
        if (directory is null) return "Could not write to the sample folders";

        var downloaded = 0;
        var failed = 0;
        foreach (var (_, fileName) in missing)
        {
            var destination = Path.Combine(directory, fileName);
            if (File.Exists(destination)) continue;
            try
            {
                await SaveSampleAsync(client, fileName, destination, overwrite: false).ConfigureAwait(false);
                downloaded++;
            }
            catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
            {
                if (!File.Exists(destination)) failed++;
            }
        }

        if (failed > 0) return $"Downloaded {downloaded}. Unable to download {failed}.";
        if (downloaded == 0) return "No new sample files";
        return directory == userDirectory ? $"Downloaded {downloaded} to your sample folder" : $"Downloaded {downloaded} beside Galago";
    }

    private static (string Title, string FileName)[] FindMissingSamples(
        IReadOnlyList<(string Title, string FileName)> samples, string? installedDirectory, string userDirectory) =>
        samples.Where(sample =>
            (installedDirectory is null || !File.Exists(Path.Combine(installedDirectory, sample.FileName))) &&
            !File.Exists(Path.Combine(userDirectory, sample.FileName))).ToArray();

    private static bool CanWriteSamples(string? directory)
    {
        if (directory is null) return false;
        try
        {
            Directory.CreateDirectory(directory);
            using var probe = new FileStream(Path.Combine(directory, Path.GetRandomFileName()),
                FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static (string Title, string FileName)[] ParseSampleFiles(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new JsonException("Expected a GitHub directory listing.");

        var files = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in document.RootElement.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object ||
                !entry.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String ||
                type.GetString() != "file" ||
                !entry.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String ||
                name.GetString() is not { Length: > 0 } fileName ||
                fileName.IndexOfAny(InvalidSampleFileNameCharacters) >= 0 || fileName.Any(char.IsControl) ||
                IsReservedFileName(fileName))
                continue;

            var extension = Path.GetExtension(fileName);
            if (fileName.Length > extension.Length &&
                (extension.Equals(".gh", StringComparison.OrdinalIgnoreCase) ||
                 extension.Equals(".ghx", StringComparison.OrdinalIgnoreCase)))
                files.Add(fileName);
        }

        return files.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(name => name, StringComparer.Ordinal)
            .Select(name => (DefaultSampleFiles.FirstOrDefault(sample => sample.FileName == name).Title ??
                Path.GetFileNameWithoutExtension(name).Replace('-', ' ').Replace('_', ' '), name))
            .ToArray();
    }

    private static bool IsReservedFileName(string fileName)
    {
        var stem = fileName.Split('.', 2)[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" ||
            stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            "123456789¹²³".Contains(stem[3]);
    }

    private static void Open(string target, string error = "Could not open the browser.")
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch
        {
            Show(error + "\n" + target);
        }
    }

    private static void Show(string text) =>
        MessageBox.Show(global::Grasshopper.Instances.DocumentEditor, text, "Galago HUB", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
