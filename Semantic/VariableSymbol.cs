using System.Reflection.Emit;

public class VariableSymbol
{
    public string Name { get; set; }

    public Type Type { get; set; }

    public LocalBuilder Local { get; set; }

    public VariableSymbol(
        string name,
        Type type,
        LocalBuilder local)
    {
        Name = name;
        Type = type;
        Local = local;
    }
}
