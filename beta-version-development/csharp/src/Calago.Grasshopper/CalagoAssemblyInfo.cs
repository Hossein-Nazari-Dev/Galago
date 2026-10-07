using System.Drawing;
using Grasshopper.Kernel;

namespace Calago.Grasshopper;

public sealed class CalagoAssemblyInfo : GH_AssemblyInfo
{
    public override string Name => "CALAGO";
    public override Bitmap? Icon => IconLoader.Load();
    public override string Description => "Visibility and isovist analysis tools.";
    public override Guid Id => new("8C58F178-097F-4DE7-91D4-24838F2C6077");
    public override string AuthorName => "CALAGO";
    public override string AuthorContact => "";
}
