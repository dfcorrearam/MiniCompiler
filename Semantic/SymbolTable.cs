using System.Reflection.Emit;

public class SymbolTable
{
    private readonly Dictionary<string, VariableSymbol> _locals = new();
    private readonly SymbolTable? _parent;
    private readonly Dictionary<string, int> _parameters = new();

    public SymbolTable(SymbolTable? parent = null)
    {
        _parent = parent;
    }

    // Esto es lo que faltaba
    public SymbolTable? Parent => _parent;

    public VariableSymbol Declare(
    string name,
    Type type,
    ILGenerator il)
	{
    	var local = il.DeclareLocal(type);
	
    	var symbol =
        	new VariableSymbol(
            	name,
            	type,
            	local);
	
    	_locals[name] = symbol;
	
    	return symbol;
	}
    
    public void DeclareParameter(string name, int index)
	{
    	_parameters[name] = index;
	}

    public object Resolve(string name)
	{
    	if (_parameters.TryGetValue(name, out var index))
        	return index;
	
    	if (_locals.TryGetValue(name, out var symbol))
        	return symbol;
	
    	if (_parent != null)
        	return _parent.Resolve(name);
	
    	throw new Exception($"Variable '{name}' not defined");
	}
	
    public bool Exists(string name)
	{
    	if (_locals.ContainsKey(name))
        	return true;
	
    	if (_parameters.ContainsKey(name))
        	return true;
	
    	if (_parent != null)
        	return _parent.Exists(name);
	
    	return false;
	}
    
    public void DeclareExisting(
    string name,
    Type type,
    LocalBuilder local)
	{
    	_locals[name] =
        	new VariableSymbol(
            	name,
            	type,
            	local);
	}
}

public class ParameterSymbol
{
    public string Name;
    public int Index;
}
