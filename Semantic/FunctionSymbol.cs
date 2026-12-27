using System.Reflection.Emit;

public class FunctionSymbol
{
    public string Name { get; }

    public List<string> Parameters { get; }

    public DynamicMethod? Method { get; set; }
    
    public Delegate? CompiledDelegate { get; set; }
    
    public Type ReturnType { get; set; } = typeof(int);
    
    public List<Type> ParameterTypes { get; set; }
    = new();

    public FunctionSymbol(
        string name,
        List<string> parameters,
        DynamicMethod? method)
    {
        Name = name;
        Parameters = parameters;
        Method = method;
    }
}
