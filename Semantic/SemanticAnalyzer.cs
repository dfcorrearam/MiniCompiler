public class SemanticAnalyzer
{
    private readonly CompilationContext _context;
    private Dictionary<string, Type> _variables = new();
    private HashSet<string> _parameters = new();
    private FunctionSymbol? _currentFunction;

    public SemanticAnalyzer(CompilationContext context)
    {
        _context = context;
    }

    public void Analyze(BlockStmt program)
    {
        foreach (var statement in program.Statements)
        {
            if (statement is FunctionDeclaration function)
                AnalyzeFunction(function);
        }

        _currentFunction = null;
        _variables = new Dictionary<string, Type>();
        foreach (var statement in program.Statements)
        {
            if (statement is not FunctionDeclaration)
                AnalyzeStatement(statement);
        }
    }

    public Type GetExpressionType(Expr expression)
    {
        return AnalyzeExpression(expression);
    }

    private void AnalyzeFunction(FunctionDeclaration function)
    {
        _currentFunction = _context.Functions[function.Name];
        _variables = new Dictionary<string, Type>();
        _parameters = new HashSet<string>();

        foreach (var parameter in function.Parameters)
        {
            if (!_variables.TryAdd(parameter, typeof(int)))
                throw new Exception(
                    $"Parameter '{parameter}' is duplicated in function '{function.Name}'");
            _parameters.Add(parameter);
        }

        foreach (var statement in function.Body.Statements)
            AnalyzeStatement(statement);

        if (!ReturnsOnEveryPath(function.Body))
            throw new Exception(
                $"Function '{function.Name}' must return a value on every path");
    }

    private void AnalyzeStatement(Stmt statement)
    {
        switch (statement)
        {
            case BlockStmt block:
                foreach (var child in block.Statements)
                    AnalyzeStatement(child);
                break;

            case ExpressionStmt expression:
                AnalyzeExpression(expression.Expression);
                break;

            case PrintStmt print:
                AnalyzeExpression(print.Expression);
                break;

            case IfStmt conditional:
                RequireInteger(
                    AnalyzeExpression(conditional.Condition),
                    "if condition");
                AnalyzeStatement(conditional.ThenBranch);
                if (conditional.ElseBranch is not null)
                    AnalyzeStatement(conditional.ElseBranch);
                break;

            case WhileStmt loop:
                RequireInteger(
                    AnalyzeExpression(loop.Condition),
                    "while condition");
                AnalyzeStatement(loop.Body);
                break;

            case ReturnStmt returnStatement:
                if (_currentFunction is null)
                    throw new Exception("return outside function");

                RequireInteger(
                    AnalyzeExpression(returnStatement.Expression),
                    $"return value in function '{_currentFunction.Name}'");
                break;

            case FunctionDeclaration:
                throw new Exception("Nested function declarations are not supported");

            default:
                throw new Exception($"Unsupported statement: {statement.GetType().Name}");
        }
    }

    private Type AnalyzeExpression(Expr expression)
    {
        switch (expression)
        {
            case NumberExpr:
                return typeof(int);

            case StringExpr:
                return typeof(string);

            case VariableExpr variable:
                if (_variables.TryGetValue(variable.Name, out var variableType))
                    return variableType;
                throw new Exception($"Undefined variable '{variable.Name}'");

            case AssignmentExpr assignment:
            {
                if (_parameters.Contains(assignment.Name))
                    throw new Exception(
                        $"Cannot assign to parameter '{assignment.Name}'");

                var valueType = AnalyzeExpression(assignment.Value);
                if (valueType != typeof(int))
                    throw new Exception(
                        $"Only integer variables are supported ('{assignment.Name}')");

                if (_variables.TryGetValue(assignment.Name, out var existingType) &&
                    existingType != valueType)
                {
                    throw new Exception(
                        $"Cannot assign {valueType.Name} to {existingType.Name} variable '{assignment.Name}'");
                }

                _variables[assignment.Name] = valueType;
                return valueType;
            }

            case BinaryExpr binary:
                return AnalyzeBinaryExpression(binary);

            case UnaryExpr unary:
                RequireInteger(
                    AnalyzeExpression(unary.Right),
                    $"operator '{unary.Operator.Text}'");
                return typeof(int);

            case CallExpr call:
                if (!_context.Functions.TryGetValue(call.FunctionName, out var function))
                    throw new Exception($"Undefined function '{call.FunctionName}'");

                if (call.Arguments.Count != function.ParameterTypes.Count)
                {
                    throw new Exception(
                        $"Function '{call.FunctionName}' expects {function.ParameterTypes.Count} arguments, got {call.Arguments.Count}");
                }

                for (var i = 0; i < call.Arguments.Count; i++)
                {
                    RequireInteger(
                        AnalyzeExpression(call.Arguments[i]),
                        $"argument {i + 1} of function '{call.FunctionName}'");
                }

                return function.ReturnType;

            default:
                throw new Exception($"Unsupported expression: {expression.GetType().Name}");
        }
    }

    private Type AnalyzeBinaryExpression(BinaryExpr binary)
    {
        var leftType = AnalyzeExpression(binary.Left);
        var rightType = AnalyzeExpression(binary.Right);

        if (binary.Operator.Type == TokenType.Plus &&
            leftType == typeof(string) &&
            rightType == typeof(string))
        {
            return typeof(string);
        }

        RequireInteger(leftType, $"left operand of '{binary.Operator.Text}'");
        RequireInteger(rightType, $"right operand of '{binary.Operator.Text}'");

        return binary.Operator.Type switch
        {
            TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash
                => typeof(int),
            TokenType.Greater or TokenType.Less or TokenType.GreaterEq or
                TokenType.LessEq or TokenType.EqualsEquals or TokenType.AndAnd or
                TokenType.OrOr => typeof(int),
            _ => throw new Exception(
                $"Unsupported binary operator '{binary.Operator.Text}'")
        };
    }

    private static void RequireInteger(Type type, string context)
    {
        if (type != typeof(int))
            throw new Exception($"{context} must be an integer, got {type.Name}");
    }

    private static bool ReturnsOnEveryPath(BlockStmt block)
    {
        foreach (var statement in block.Statements)
        {
            if (statement is ReturnStmt)
                return true;

            if (statement is IfStmt conditional &&
                conditional.ElseBranch is not null &&
                ReturnsOnEveryPath(conditional.ThenBranch) &&
                ReturnsOnEveryPath(conditional.ElseBranch))
            {
                return true;
            }

            if (statement is BlockStmt nested && ReturnsOnEveryPath(nested))
                return true;
        }

        return false;
    }

    private static bool ReturnsOnEveryPath(Stmt statement)
    {
        return statement switch
        {
            BlockStmt block => ReturnsOnEveryPath(block),
            ReturnStmt => true,
            IfStmt conditional =>
                conditional.ElseBranch is not null &&
                ReturnsOnEveryPath(conditional.ThenBranch) &&
                ReturnsOnEveryPath(conditional.ElseBranch),
            _ => false
        };
    }
}
