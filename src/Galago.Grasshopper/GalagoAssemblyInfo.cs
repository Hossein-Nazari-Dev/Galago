using System.Drawing;
using System.Reflection;
using Grasshopper.Kernel;

namespace Galago.Grasshopper;

public sealed class GalagoAssemblyInfo : GH_AssemblyInfo
{
    public override string Name => "Galago";
    public override string Version => typeof(GalagoAssemblyInfo).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? base.Version;
    public override Bitmap? Icon => IconLoader.Load();
    public override string Description => "Visibility and isovist analysis tools.";
    public override GH_LibraryLicense License => GH_LibraryLicense.opensource;
    public override Guid Id => new("8C58F178-097F-4DE7-91D4-24838F2C6077");
    public override string AuthorName => typeof(GalagoAssemblyInfo).Assembly
        .GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? Name;
    public override string AuthorContact => "Nexonest.contact@gmail.com";
}
