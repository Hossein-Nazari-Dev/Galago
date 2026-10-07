namespace Calago.Grasshopper.Hub;

internal sealed class HubLinks
{
    internal string CommunityUrl { get; init; } = "";
    internal string LearnUrl { get; init; } = "https://github.com/Hossein-Nazari-Dev/isovist_plugin";
    internal string RepositoryUrl { get; init; } = "https://github.com/Hossein-Nazari-Dev/isovist_plugin";

    internal static HubLinks Load() => new();

    internal static bool IsHttps(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
