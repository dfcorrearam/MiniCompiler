using System.Reflection.Emit;
using System.Linq.Expressions;

public class ILGeneratorVisitor
{
    private readonly ILGenerator _il;
    private SymbolTable _symbols;
    private Label _returnLabel;

    private readonly CompilationContext _context;    
    
    public SymbolTable Symbols => _symbols;

	public ILGeneratorVisitor(ILGenerator il, CompilationContext context, SymbolTable symbols = null)
	{
    	_il = il;
    	_context = context;
    	_symbols = symbols ?? new SymbolTable();
	}

    public void Emit(Expr expr)
    {
    	Console.WriteLine($"EMIT: {expr.GetType().Name}");
    	
    	if (expr == null)
        	throw new Exception("Emit received NULL expression");

    	Console.WriteLine($"EMIT: {expr.GetType().Name}");
    
    	if (expr is BlockExpr block)
		{
    		for (int i = 0; i < block.Statements.Count; i++)
    		{
        		Emit(block.Statements[i]);
        		Console.WriteLine("EMIT: " + expr.GetType().Name);
    		}
		
    		return;
		}
		
        if (expr is NumberExpr n)
        {
            _il.Emit(OpCodes.Ldc_I4, n.Value);
            return;
        }

        if (expr is VariableExpr v)
		{
    		var symbol = _symbols.Resolve(v.Name);
		
    		if (symbol is int argIndex)
    		{
        		_il.Emit(OpCodes.Ldarg, argIndex);
        		return;
    		}
		
    		if (symbol is VariableSymbol variable)
    		{
        		if (variable.Local == null)
        			throw new Exception($"Local is null for {v.Name}");

    			_il.Emit(OpCodes.Ldloc, variable.Local);
    			return;
    		}
		
    		throw new Exception($"Unknown symbol type for {v.Name}");
		}
		
        if (expr is AssignmentExpr a)
		{
			if (a.Value == null)
        		throw new Exception("AssignmentExpr.Value is null");
        
    		Emit(a.Value);
    		Console.WriteLine("EMIT: " + expr.GetType().Name);
		
    		// 🔥 SI YA EXISTE
    		if (_symbols.Exists(a.Name))
    		{
        		var symbol = _symbols.Resolve(a.Name);
		
        		// parámetro
        		if (symbol is int)
        		{
            		throw new Exception(
                		"Cannot assign to parameter");
        		}
		
        		// local existente
        		if (symbol is VariableSymbol existingLocal)
        		{
            		_il.Emit(OpCodes.Stloc, existingLocal.Local);
            		_il.Emit(OpCodes.Ldloc, existingLocal.Local);
            		return;
        		}
    		}
		
    		// 🔥 VARIABLE NUEVA
    		var variable =
    			_symbols.Declare(
        			a.Name,
        			typeof(int),
        			_il);
		
    		_il.Emit(OpCodes.Stloc, variable.Local);
		
    		// dejar valor en stack
    		_il.Emit(OpCodes.Ldloc, variable.Local);
		
    		return;
		}

        if (expr is BinaryExpr b)
		{
			Console.WriteLine($"Binary operator: {b.Operator.Type}");
			
			if (b.Left == null || b.Right == null)
        		throw new Exception("BinaryExpr has null Left or Right");
		
    		switch (b.Operator.Type)
    		{
        		case TokenType.Plus:
				{
    				// string + string
    				if (b.Left is StringExpr ||
        				b.Right is StringExpr)
    				{
        				Emit(b.Left);
        				Console.WriteLine("EMIT: " + expr.GetType().Name);
        				Emit(b.Right);
        				Console.WriteLine("EMIT: " + expr.GetType().Name);
				
        				var concat =
            				typeof(string).GetMethod(
                				"Concat",
                				new[] { typeof(string), typeof(string) });
				
        				_il.Emit(OpCodes.Call, concat!);
						return;
    				}
					else
					{
    					// int + int
    					Emit(b.Left);
    					Console.WriteLine("EMIT: " + expr.GetType().Name);
    					Emit(b.Right);
    					Console.WriteLine("EMIT: " + expr.GetType().Name);
					
    					_il.Emit(OpCodes.Add);
						
    					break;
    				}
				}
        		case TokenType.Minus:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Sub);
    				break;
				}
				
				case TokenType.Star:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Mul);
    				break;
				}
				
				case TokenType.Slash:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Div);
    				break;
				}
        		// comparadores
        		case TokenType.Greater:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Cgt);
    				break;
				}
				
				case TokenType.Less:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Clt);
    				break;
				}
				
				case TokenType.EqualsEquals:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Ceq);
    				break;
				}
        		case TokenType.GreaterEq:
            		_il.Emit(OpCodes.Clt);       // left < right ?
            		_il.Emit(OpCodes.Ldc_I4_0);  // 0
            		_il.Emit(OpCodes.Ceq);       // left >= right
            		break;
        		case TokenType.LessEq:
            		_il.Emit(OpCodes.Cgt);       // left > right ?
            		_il.Emit(OpCodes.Ldc_I4_0);
            		_il.Emit(OpCodes.Ceq);       // left <= right
            		break;
            	case TokenType.AndAnd:
				{
    				Emit(b.Left);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
				
    				var falseLabel = _il.DefineLabel();
    				var endLabel = _il.DefineLabel();
				
    				_il.Emit(OpCodes.Brfalse, falseLabel);
				
    				Emit(b.Right);
    				Console.WriteLine("EMIT: " + expr.GetType().Name);
				
    				_il.Emit(OpCodes.Br, endLabel);
				
    				_il.MarkLabel(falseLabel);
    				_il.Emit(OpCodes.Ldc_I4_0);
				
    				_il.MarkLabel(endLabel);
    				break;
				}
    			case TokenType.OrOr:
				{
    				Emit(b.Left);
					Console.WriteLine("EMIT: " + expr.GetType().Name);
    				var trueLabel = _il.DefineLabel();
    				var endLabel = _il.DefineLabel();
				
    				_il.Emit(OpCodes.Brtrue, trueLabel);
				
    				Emit(b.Right);
					Console.WriteLine("EMIT: " + expr.GetType().Name);
    				_il.Emit(OpCodes.Br, endLabel);
				
    				_il.MarkLabel(trueLabel);
    				_il.Emit(OpCodes.Ldc_I4_1);
				
    				_il.MarkLabel(endLabel);
    				break;
				}
    		}
		}
		
		if (expr is UnaryExpr u)
		{
    		Emit(u.Right);
    		Console.WriteLine("EMIT: " + expr.GetType().Name);
		
    		switch (u.Operator.Type)
    		{
        		case TokenType.Bang:
            		_il.Emit(OpCodes.Ldc_I4_0);
            		_il.Emit(OpCodes.Ceq);
            		break;
    		}
		
    		return;
		}
		
		if (expr is CallExpr call)
		{
			if (call.FunctionName == null)
    			throw new Exception("CallExpr has null function name");

			if (!_context.Functions.ContainsKey(call.FunctionName))
    			throw new Exception($"Function not found: {call.FunctionName}");
    
    		if (!_context.Functions.TryGetValue(call.FunctionName, out var fn))
        		throw new Exception($"Function not defined: {call.FunctionName}");
		
    		foreach (var arg in call.Arguments)
    		{
    			if (arg == null)
        			throw new Exception("Null argument in CallExpr");
        		
        		Console.WriteLine($"EMIT TYPE: {expr.GetType().Name}");
    			Emit(arg);
    			Console.WriteLine("EMIT: " + expr.GetType().Name);
    		}
			
			if (fn.Method == null)
    			throw new Exception($"Function method null: {call.FunctionName}");

			_il.Emit(OpCodes.Call, fn.Method);
    		return;
		}
		
		if (expr is StringExpr s)
		{
    		_il.Emit(OpCodes.Ldstr, s.Value);
    		return;
		}
    }
	
	public void EmitStatement(Stmt stmt, bool preserveValue = false)
	{
    	if (stmt is ExpressionStmt es)
		{
    		Emit(es.Expression);
		
    		if (!preserveValue)
        		_il.Emit(OpCodes.Pop);
		
    		return;
		}
	
    	if (stmt is BlockStmt block)
    	{
    		//EnterScope();
        	foreach (var s in block.Statements)
        	{
            	EmitStatement(s);
            }	
            //ExitScope();
        	return;
    	}
	
    	if (stmt is IfStmt ifs)
    	{
        	var elseLabel = _il.DefineLabel();
        	var endLabel = _il.DefineLabel();
	
        	// Emitir condición
        	Emit(ifs.Condition);
        	// Si condición == 0, saltar al else
        	_il.Emit(OpCodes.Brfalse, elseLabel);
	
        	// Then branch
        	EmitStatement(ifs.ThenBranch);
        	_il.Emit(OpCodes.Br, endLabel);
	
        	// Else branch
        	_il.MarkLabel(elseLabel);
        	if (ifs.ElseBranch != null)
        	{
            	EmitStatement(ifs.ElseBranch);
			}
			
			Console.WriteLine($"IF: ElseBranch null? {ifs.ElseBranch == null}");
			
        	_il.MarkLabel(endLabel);
        	return;
    	}
    	
    	if (stmt is WhileStmt ws)
		{
    		var startLabel = _il.DefineLabel();
    		var endLabel = _il.DefineLabel();
		
    		_il.MarkLabel(startLabel);
		
    		Emit(ws.Condition);
		
    		_il.Emit(OpCodes.Brfalse, endLabel);
		
    		EmitStatement(ws.Body);
		
    		_il.Emit(OpCodes.Br, startLabel);
		
    		_il.MarkLabel(endLabel);
		
    		return;
		}
		
		if (stmt is PrintStmt ps)
		{
    		Emit(ps.Expression);
		
    		var exprType =
        		ps.Expression switch
        		{
            		StringExpr => typeof(string),
            		_ => typeof(int)
        		};
		
    		var writeLine =
        		typeof(Console).GetMethod(
            		nameof(Console.WriteLine),
            		new[] { exprType });
		
    		_il.Emit(OpCodes.Call, writeLine!);
		
    		return;
		}
		
		if (stmt is ReturnStmt rs)
		{
    		Emit(rs.Expression);
		
    		_il.Emit(OpCodes.Ret);
    		return;
		}
	}
	
	public void EnterScope()
	{
    	_symbols = new SymbolTable(_symbols);
	}
	
	public void ExitScope()
	{
    	_symbols = _symbols.Parent;
	}
	
	private bool HasExplicitReturn(BlockStmt block)
	{
    	foreach (var stmt in block.Statements)
    	{
        	if (stmt is ReturnStmt)
            	return true;
	
        	if (stmt is BlockStmt nested)
        	{
            	if (HasExplicitReturn(nested))
                	return true;
        	}
	
        	if (stmt is IfStmt ifs)
        	{
            	if (ifs.ThenBranch is BlockStmt thenBlock)
            	{
                	if (HasExplicitReturn(thenBlock))
                    	return true;
            	}
	
            	if (ifs.ElseBranch is BlockStmt elseBlock)
            	{
                	if (HasExplicitReturn(elseBlock))
                    	return true;
            	}
        	}
    	}
	
    	return false;
	}
	
	public void SetSymbols(SymbolTable symbols)
	{
    	_symbols = symbols;
	}
}
