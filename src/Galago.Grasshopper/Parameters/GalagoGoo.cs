using Grasshopper.Kernel.Types;

namespace Galago.Grasshopper.Parameters;

public abstract class GalagoGoo<T>(string typeName, string description) : GH_Goo<T> where T : class
{
    public override bool IsValid => Value is not null;
    public override string TypeName => $"Galago {typeName}";
    public override string TypeDescription => description;
    public override IGH_Goo Duplicate() => (IGH_Goo)MemberwiseClone();
    public override object ScriptVariable() => Value!;
    public override string ToString() => Value?.ToString() ?? $"Empty {TypeName}";

    public override bool CastFrom(object source)
    {
        if (GrasshopperValue.Unwrap(source) is not T value)
            return false;

        Value = value;
        return true;
    }
}
