public class FunctionSymbol
{
    public string Name { get; }

    public List<string> Parameters { get; }

    public FunctionDeclaration Declaration { get; }

    public Dictionary<string, FunctionSpecialization> Specializations { get; }
        = new();

    public FunctionSymbol(FunctionDeclaration declaration)
    {
        Declaration = declaration;
        Name = declaration.Name;
        Parameters = declaration.Parameters;
    }
}
