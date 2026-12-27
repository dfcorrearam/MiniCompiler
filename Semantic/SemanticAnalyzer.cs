public class SemanticAnalyzer
{
    private Dictionary<string, Type> _variables = new();
	private Type? _currentReturnType;
	private readonly CompilationContext _context;
	private bool _insideFunction = false;
	
	public SemanticAnalyzer(CompilationContext context)
	{
    	_context = context;
	}

    public void Analyze(BlockStmt program)
	{
    	foreach (var stmt in program.Statements)
    	{
        	if (stmt is FunctionDeclaration)
            	AnalyzeStatement(stmt);
    	}
	
    	foreach (var stmt in program.Statements)
    	{
        	if (stmt is not FunctionDeclaration)
            	AnalyzeStatement(stmt);
    	}
	}
    
    public Type GetExpressionType(Expr expr)
	{
    	return AnalyzeExpression(expr);
	}

    private void AnalyzeStatement(Stmt stmt)
	{
    	if (stmt is ExpressionStmt es)
    	{
        	AnalyzeExpression(es.Expression);
	
        	if (es.Expression is AssignmentExpr a)
        	{
            	var valueType = AnalyzeExpression(a.Value);
	
            	if (_variables.TryGetValue(a.Name, out var existing))
            	{
                	if (existing != valueType)
                	{
                    	throw new Exception(
                        	$"Type error: cannot assign {valueType} to {existing}");
                	}
            	}
            	else
            	{
                	_variables[a.Name] = valueType;
            	}
        	}
    	}
    	
    	if (stmt is FunctionDeclaration fd)
		{
			_insideFunction = true;
    		var oldVars = new Dictionary<string, Type>(_variables);
		
    		var paramTypes = new List<Type>();
		
    		// 1. parámetros (por ahora int, consistente con add)
    		for (int i = 0; i < fd.Parameters.Count; i++)
    		{
        		_variables[fd.Parameters[i]] = typeof(int);
        		paramTypes.Add(typeof(int));
    		}
		
    		_context.Functions[fd.Name].ParameterTypes = paramTypes;
		
    		// 2. inferir return type SOLO desde returns
    		Type? returnType = null;
		
    		foreach (var s in fd.Body.Statements)
    		{
        		if (s is ReturnStmt returnStmt)
        		{
            		var t = AnalyzeExpression(returnStmt.Expression);
		
            		if (returnType == null)
                		returnType = t;
            		else if (returnType != t)
                		throw new Exception(
                    		$"Mixed return types in {fd.Name}: {returnType} vs {t}");
        		}
    		}
		
    		if (returnType == null)
        		throw new Exception($"Function '{fd.Name}' missing return");
		
    		_context.Functions[fd.Name].ReturnType = returnType;
		
    		// 3. ahora sí analizar body (con contexto correcto)
    		foreach (var s in fd.Body.Statements)
    		{
        		AnalyzeStatement(s);
    		}
		
    		_variables = oldVars;
    		_insideFunction = false;
		}
		
		if (stmt is ReturnStmt rs)
		{
    		if (!_insideFunction)
        		throw new Exception("return outside function");
		
    		var exprType = AnalyzeExpression(rs.Expression);
		
    		var fn = _context.Functions.Values
        		.FirstOrDefault(f => f.ParameterTypes != null);
		
    		if (fn != null && fn.ReturnType != exprType)
        		throw new Exception(
            		$"Return type mismatch: expected {fn.ReturnType}, got {exprType}");
		}
	}

    private Type AnalyzeExpression(Expr expr)
	{
    	if (expr is NumberExpr)
        	return typeof(int);
	
    	if (expr is StringExpr)
        	return typeof(string);
	
    	if (expr is VariableExpr v)
    	{
        	if (_variables.TryGetValue(v.Name, out var type))
            	return type;
	
        	throw new Exception($"Undefined variable {v.Name}");
    	}
	
    	if (expr is BinaryExpr b)
    	{
        	var leftType = AnalyzeExpression(b.Left);
        	var rightType = AnalyzeExpression(b.Right);
        	
        	if (leftType != rightType)
    			throw new Exception("Type mismatch in +");
	
        	switch (b.Operator.Type)
        	{
            	case TokenType.Plus:
	
                	if (leftType == typeof(int) && rightType == typeof(int))
                    	return typeof(int);
	
                	if (leftType == typeof(string) || rightType == typeof(string))
                    	return typeof(string);
	
                	throw new Exception(
                    	$"Invalid '+' between {leftType} and {rightType}");
	
            	case TokenType.Minus:
            	case TokenType.Star:
            	case TokenType.Slash:
	
                	if (leftType == typeof(int) && rightType == typeof(int))
                    	return typeof(int);
	
                	throw new Exception(
                    	$"Invalid numeric operation between {leftType} and {rightType}");
	
            	default:
                	return typeof(int);
        	}
    	}
    	
    	if (expr is CallExpr call)
		{
    		if (!_context.Functions.TryGetValue(call.FunctionName, out var fn))
        		throw new Exception($"Undefined function {call.FunctionName}");
		
    		if (call.Arguments.Count != fn.Parameters.Count)
        		throw new Exception(
            		$"Function {call.FunctionName} expects {fn.Parameters.Count} args, got {call.Arguments.Count}");
		
    		for (int i = 0; i < call.Arguments.Count; i++)
    		{
        		var argType = AnalyzeExpression(call.Arguments[i]);
        		var paramType = fn.ParameterTypes[i];
		
        		if (argType != paramType)
        		{
            		throw new Exception(
                		$"Argument {i} type mismatch: expected {paramType}, got {argType}");
        		}
    		}
		
    		return fn.ReturnType;
		}
	
    	return typeof(int);
	}
	
	private bool HasReturn(List<Stmt> stmts)
	{
    	foreach (var s in stmts)
    	{
        	if (s is ReturnStmt)
            	return true;
	
        	if (s is IfStmt ifs)
        	{
            	bool thenReturns = false;
            	bool elseReturns = false;
	
            	if (ifs.ThenBranch is BlockStmt tb)
                	thenReturns = HasReturn(tb.Statements);
	
            	if (ifs.ElseBranch is BlockStmt eb)
                	elseReturns = HasReturn(eb.Statements);
	
            	if (thenReturns && elseReturns)
                	return true;
        	}
    	}
	
    	return false;
	}
}
