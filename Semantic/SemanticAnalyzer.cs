public class SemanticAnalyzer
{
    private readonly CompilationContext _context;
    private List<Dictionary<string, Type>> _scopes = new();
    private HashSet<string> _parameters = new();
    private FunctionSpecialization? _currentFunction;

    public SemanticAnalyzer(CompilationContext context)
    {
        _context = context;
    }

    public void Analyze(BlockStmt program)
    {
        _currentFunction = null;
        _scopes = new List<Dictionary<string, Type>> { new() };
        _parameters = new HashSet<string>();

        foreach (var function in program.Statements.OfType<FunctionDeclaration>())
        {
            if (!ReturnsOnEveryPath(function.Body))
            {
                throw new Exception(
                    $"Function '{function.Name}' must return a value on every path");
            }

            if (function.Parameters.Distinct(StringComparer.Ordinal).Count() !=
                function.Parameters.Count)
            {
                throw new Exception(
                    $"Function '{function.Name}' has duplicate parameter names");
            }
        }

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

    private void AnalyzeFunction(FunctionSpecialization specialization)
    {
        if (specialization.IsAnalyzed || specialization.IsAnalyzing)
            return;

        var function = specialization.Function;
        var oldFunction = _currentFunction;
        var oldScopes = _scopes;
        var oldParameters = _parameters;
        specialization.IsAnalyzing = true;
        _currentFunction = specialization;
        _scopes = new List<Dictionary<string, Type>> { new() };
        _parameters = new HashSet<string>();

        try
        {
            for (var i = 0; i < function.Parameters.Count; i++)
            {
                var parameter = function.Parameters[i];
                if (!_scopes[0].TryAdd(parameter, specialization.ParameterTypes[i]))
                {
                    throw new Exception(
                        $"Parameter '{parameter}' is duplicated in function '{function.Name}'");
                }

                _parameters.Add(parameter);
            }

            AnalyzeStatement(function.Declaration.Body);

            if (!ReturnsOnEveryPath(function.Declaration.Body))
            {
                throw new Exception(
                    $"Function '{function.Name}' must return a value on every path");
            }

            specialization.IsAnalyzed = true;
        }
        finally
        {
            specialization.IsAnalyzing = false;
            _currentFunction = oldFunction;
            _scopes = oldScopes;
            _parameters = oldParameters;
        }
    }

    private void AnalyzeStatement(Stmt statement)
    {
        switch (statement)
        {
            case BlockStmt block:
                AnalyzeBlock(block);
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

                var returnType = AnalyzeExpression(returnStatement.Expression);
                if (_currentFunction.HasInferredReturnType &&
                    _currentFunction.ReturnType != returnType)
                {
                    throw new Exception(
                        $"Function '{_currentFunction.Function.Name}' has mixed return types: {_currentFunction.ReturnType.Name} and {returnType.Name}");
                }

                _currentFunction.ReturnType = returnType;
                _currentFunction.HasInferredReturnType = true;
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
                if (TryResolveVariable(variable.Name, out var variableType))
                    return variableType;
                throw new Exception($"Undefined variable '{variable.Name}'");

            case AssignmentExpr assignment:
            {
                if (_parameters.Contains(assignment.Name))
                    throw new Exception(
                        $"Cannot assign to parameter '{assignment.Name}'");

                var valueType = AnalyzeExpression(assignment.Value);
                if (TryResolveVariable(assignment.Name, out var existingType))
                {
                    if (existingType != valueType)
                    {
                        throw new Exception(
                            $"Cannot assign {valueType.Name} to {existingType.Name} variable '{assignment.Name}'");
                    }

                    AssignExistingVariable(assignment.Name, valueType);
                }
                else
                {
                    _scopes[^1].Add(assignment.Name, valueType);
                }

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

                if (call.Arguments.Count != function.Parameters.Count)
                {
                    throw new Exception(
                        $"Function '{call.FunctionName}' expects {function.Parameters.Count} arguments, got {call.Arguments.Count}");
                }

                var parameterTypes = new List<Type>(call.Arguments.Count);
                for (var i = 0; i < call.Arguments.Count; i++)
                    parameterTypes.Add(AnalyzeExpression(call.Arguments[i]));

                var specialization = _context.GetOrCreateSpecialization(
                    call.FunctionName,
                    parameterTypes);
                AnalyzeFunction(specialization);
                return specialization.ReturnType;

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

    private void AnalyzeBlock(BlockStmt block)
    {
        _scopes.Add(new Dictionary<string, Type>());
        try
        {
            foreach (var statement in block.Statements)
                AnalyzeStatement(statement);
        }
        finally
        {
            _scopes.RemoveAt(_scopes.Count - 1);
        }
    }

    private bool TryResolveVariable(string name, out Type type)
    {
        for (var i = _scopes.Count - 1; i >= 0; i--)
        {
            if (_scopes[i].TryGetValue(name, out type!))
                return true;
        }

        type = null!;
        return false;
    }

    private void AssignExistingVariable(string name, Type type)
    {
        for (var i = _scopes.Count - 1; i >= 0; i--)
        {
            if (!_scopes[i].ContainsKey(name))
                continue;

            _scopes[i][name] = type;
            return;
        }

        throw new InvalidOperationException(
            $"Variable '{name}' was not found in the active scopes");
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
