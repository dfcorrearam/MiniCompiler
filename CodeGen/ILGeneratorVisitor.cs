using System.Reflection.Emit;

public class ILGeneratorVisitor
{
    private readonly ILGenerator _il;
    private readonly CompilationContext _context;
    private SymbolTable _symbols;

    public SymbolTable Symbols => _symbols;

    public ILGeneratorVisitor(
        ILGenerator il,
        CompilationContext context,
        SymbolTable? symbols = null)
    {
        _il = il;
        _context = context;
        _symbols = symbols ?? new SymbolTable();
    }

    public void Emit(Expr expression)
    {
        switch (expression)
        {
            case NumberExpr number:
                _il.Emit(OpCodes.Ldc_I4, number.Value);
                return;

            case StringExpr text:
                _il.Emit(OpCodes.Ldstr, text.Value);
                return;

            case VariableExpr variable:
                EmitVariable(variable.Name);
                return;

            case AssignmentExpr assignment:
                EmitAssignment(assignment);
                return;

            case BinaryExpr binary:
                EmitBinary(binary);
                return;

            case UnaryExpr unary when unary.Operator.Type == TokenType.Bang:
                Emit(unary.Right);
                _il.Emit(OpCodes.Ldc_I4_0);
                _il.Emit(OpCodes.Ceq);
                return;

            case CallExpr call:
                EmitCall(call);
                return;

            default:
                throw new Exception($"Unsupported expression: {expression.GetType().Name}");
        }
    }

    public void EmitStatement(Stmt statement, bool preserveValue = false)
    {
        switch (statement)
        {
            case ExpressionStmt expression:
                Emit(expression.Expression);
                if (!preserveValue)
                    _il.Emit(OpCodes.Pop);
                return;

            case BlockStmt block:
                EnterScope();
                try
                {
                    foreach (var child in block.Statements)
                        EmitStatement(child);
                }
                finally
                {
                    ExitScope();
                }
                return;

            case IfStmt conditional:
            {
                var elseLabel = _il.DefineLabel();
                var endLabel = _il.DefineLabel();

                Emit(conditional.Condition);
                _il.Emit(OpCodes.Brfalse, elseLabel);
                EmitStatement(conditional.ThenBranch);
                _il.Emit(OpCodes.Br, endLabel);
                _il.MarkLabel(elseLabel);

                if (conditional.ElseBranch is not null)
                    EmitStatement(conditional.ElseBranch);

                _il.MarkLabel(endLabel);
                return;
            }

            case WhileStmt loop:
            {
                var startLabel = _il.DefineLabel();
                var endLabel = _il.DefineLabel();

                _il.MarkLabel(startLabel);
                Emit(loop.Condition);
                _il.Emit(OpCodes.Brfalse, endLabel);
                EmitStatement(loop.Body);
                _il.Emit(OpCodes.Br, startLabel);
                _il.MarkLabel(endLabel);
                return;
            }

            case PrintStmt print:
                Emit(print.Expression);
                var type = GetExpressionType(print.Expression);
                var writeLine = typeof(Console).GetMethod(
                    nameof(Console.WriteLine),
                    new[] { type })
                    ?? throw new InvalidOperationException(
                        $"Console.WriteLine({type.Name}) was not found");
                _il.Emit(OpCodes.Call, writeLine);
                return;

            case ReturnStmt returnStatement:
                Emit(returnStatement.Expression);
                _il.Emit(OpCodes.Ret);
                return;

            default:
                throw new Exception($"Unsupported statement: {statement.GetType().Name}");
        }
    }

    public void EnterScope()
    {
        _symbols = new SymbolTable(_symbols);
    }

    public void ExitScope()
    {
        _symbols = _symbols.Parent
            ?? throw new InvalidOperationException("Cannot exit the root scope");
    }

    public void SetSymbols(SymbolTable symbols)
    {
        _symbols = symbols;
    }

    private void EmitVariable(string name)
    {
        var symbol = _symbols.Resolve(name);
        if (symbol is ParameterSymbol parameter)
        {
            _il.Emit(OpCodes.Ldarg, parameter.Index);
            return;
        }

        if (symbol is VariableSymbol variable)
        {
            _il.Emit(OpCodes.Ldloc, variable.Local);
            return;
        }

        throw new Exception($"Unknown symbol type for '{name}'");
    }

    private void EmitAssignment(AssignmentExpr assignment)
    {
        Emit(assignment.Value);

        if (_symbols.Exists(assignment.Name))
        {
            var symbol = _symbols.Resolve(assignment.Name);
            if (symbol is ParameterSymbol)
                throw new Exception("Cannot assign to parameter");

            if (symbol is VariableSymbol local)
            {
                _il.Emit(OpCodes.Stloc, local.Local);
                _il.Emit(OpCodes.Ldloc, local.Local);
                return;
            }
        }

        var variable = _symbols.Declare(
            assignment.Name,
            GetExpressionType(assignment.Value),
            _il);
        _il.Emit(OpCodes.Stloc, variable.Local);
        _il.Emit(OpCodes.Ldloc, variable.Local);
    }

    private void EmitBinary(BinaryExpr binary)
    {
        if (binary.Operator.Type == TokenType.AndAnd)
        {
            var falseLabel = _il.DefineLabel();
            var endLabel = _il.DefineLabel();
            Emit(binary.Left);
            _il.Emit(OpCodes.Brfalse, falseLabel);
            Emit(binary.Right);
            _il.Emit(OpCodes.Br, endLabel);
            _il.MarkLabel(falseLabel);
            _il.Emit(OpCodes.Ldc_I4_0);
            _il.MarkLabel(endLabel);
            return;
        }

        if (binary.Operator.Type == TokenType.OrOr)
        {
            var trueLabel = _il.DefineLabel();
            var endLabel = _il.DefineLabel();
            Emit(binary.Left);
            _il.Emit(OpCodes.Brtrue, trueLabel);
            Emit(binary.Right);
            _il.Emit(OpCodes.Br, endLabel);
            _il.MarkLabel(trueLabel);
            _il.Emit(OpCodes.Ldc_I4_1);
            _il.MarkLabel(endLabel);
            return;
        }

        Emit(binary.Left);
        Emit(binary.Right);

        switch (binary.Operator.Type)
        {
            case TokenType.Plus when GetExpressionType(binary) == typeof(string):
                var concat = typeof(string).GetMethod(
                    nameof(string.Concat),
                    new[] { typeof(string), typeof(string) })
                    ?? throw new InvalidOperationException(
                        "String.Concat(string, string) was not found");
                _il.Emit(OpCodes.Call, concat);
                break;

            case TokenType.Plus:
                _il.Emit(OpCodes.Add);
                break;
            case TokenType.Minus:
                _il.Emit(OpCodes.Sub);
                break;
            case TokenType.Star:
                _il.Emit(OpCodes.Mul);
                break;
            case TokenType.Slash:
                _il.Emit(OpCodes.Div);
                break;
            case TokenType.Greater:
                _il.Emit(OpCodes.Cgt);
                break;
            case TokenType.Less:
                _il.Emit(OpCodes.Clt);
                break;
            case TokenType.EqualsEquals:
                _il.Emit(OpCodes.Ceq);
                break;
            case TokenType.GreaterEq:
                _il.Emit(OpCodes.Clt);
                _il.Emit(OpCodes.Ldc_I4_0);
                _il.Emit(OpCodes.Ceq);
                break;
            case TokenType.LessEq:
                _il.Emit(OpCodes.Cgt);
                _il.Emit(OpCodes.Ldc_I4_0);
                _il.Emit(OpCodes.Ceq);
                break;
            default:
                throw new Exception(
                    $"Unsupported binary operator '{binary.Operator.Text}'");
        }
    }

    private void EmitCall(CallExpr call)
    {
        var parameterTypes = call.Arguments
            .Select(GetExpressionType)
            .ToList();
        var specialization = _context.GetOrCreateSpecialization(
            call.FunctionName,
            parameterTypes);

        foreach (var argument in call.Arguments)
            Emit(argument);

        var method = specialization.Method
            ?? throw new Exception(
                $"Function specialization is missing: {call.FunctionName}");
        _il.Emit(OpCodes.Call, method);
    }

    private Type GetExpressionType(Expr expression)
    {
        return expression switch
        {
            NumberExpr => typeof(int),
            StringExpr => typeof(string),
            VariableExpr variable when _symbols.Resolve(variable.Name) is VariableSymbol symbol
                => symbol.Type,
            VariableExpr variable when _symbols.Resolve(variable.Name) is ParameterSymbol parameter
                => parameter.Type,
            AssignmentExpr assignment => GetExpressionType(assignment.Value),
            CallExpr call => _context.GetOrCreateSpecialization(
                call.FunctionName,
                call.Arguments.Select(GetExpressionType).ToList()).ReturnType,
            BinaryExpr { Operator.Type: TokenType.Plus } binary =>
                GetExpressionType(binary.Left) == typeof(string) &&
                GetExpressionType(binary.Right) == typeof(string)
                    ? typeof(string)
                    : typeof(int),
            _ => typeof(int)
        };
    }
}
