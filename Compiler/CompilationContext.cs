using System.Reflection.Emit;

public class CompilationContext
{
    public Dictionary<string, FunctionSymbol> Functions { get; }
        = new();
}
