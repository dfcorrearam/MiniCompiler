using System.Reflection.Emit;

public class SymbolTable
{
    private readonly Dictionary<string, VariableSymbol> _locals = new();
    private readonly SymbolTable? _parent;
    private readonly Dictionary<string, ParameterSymbol> _parameters = new();

    public SymbolTable(SymbolTable? parent = null)
    {
        _parent = parent;
    }

    public SymbolTable? Parent => _parent;

    public VariableSymbol Declare(string name, Type type, ILGenerator il)
    {
        var local = il.DeclareLocal(type);
        var symbol = new VariableSymbol(name, type, local);
        _locals[name] = symbol;
        return symbol;
    }

    public void DeclareParameter(string name, int index, Type? type = null)
    {
        _parameters[name] = new ParameterSymbol(name, index, type ?? typeof(int));
    }

    public object Resolve(string name)
    {
        if (_parameters.TryGetValue(name, out var parameter))
            return parameter;

        if (_locals.TryGetValue(name, out var symbol))
            return symbol;

        if (_parent is not null)
            return _parent.Resolve(name);

        throw new Exception($"Variable '{name}' not defined");
    }

    public bool Exists(string name)
    {
        return _locals.ContainsKey(name) ||
               _parameters.ContainsKey(name) ||
               (_parent?.Exists(name) ?? false);
    }

    public void DeclareExisting(string name, Type type, LocalBuilder local)
    {
        _locals[name] = new VariableSymbol(name, type, local);
    }
}

public sealed record ParameterSymbol(string Name, int Index, Type Type);
