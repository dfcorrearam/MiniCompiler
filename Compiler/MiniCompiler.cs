using System.Reflection.Emit;

public static class MiniCompiler
{
    public static void CompileAndRun(string source)
    {
        var context = new CompilationContext();
        var program = new Parser(new Lexer(source), context).ParseProgram();

        RegisterFunctions(program, context);
        new SemanticAnalyzer(context).Analyze(program);

        foreach (var statement in program.Statements)
        {
            if (statement is not FunctionDeclaration function)
                continue;

            var symbol = context.Functions[function.Name];
            var generator = new ILGeneratorVisitor(
                symbol.Method!.GetILGenerator(),
                context);

            for (var i = 0; i < function.Parameters.Count; i++)
                generator.Symbols.DeclareParameter(function.Parameters[i], i);

            foreach (var bodyStatement in function.Body.Statements)
                generator.EmitStatement(bodyStatement);
        }

        var mainMethod = new DynamicMethod(
            "Main",
            typeof(void),
            Type.EmptyTypes);
        var mainIL = mainMethod.GetILGenerator();
        var mainGenerator = new ILGeneratorVisitor(mainIL, context);

        foreach (var statement in program.Statements)
        {
            if (statement is not FunctionDeclaration)
                mainGenerator.EmitStatement(statement);
        }

        mainIL.Emit(OpCodes.Ret);
        ((Action)mainMethod.CreateDelegate(typeof(Action)))();
    }

    private static void RegisterFunctions(
        BlockStmt program,
        CompilationContext context)
    {
        foreach (var statement in program.Statements)
        {
            if (statement is not FunctionDeclaration function)
                continue;

            if (context.Functions.ContainsKey(function.Name))
                throw new Exception($"Function '{function.Name}' is already defined");

            var symbol = new FunctionSymbol(
                function.Name,
                function.Parameters,
                new DynamicMethod(
                    function.Name,
                    typeof(int),
                    Enumerable.Repeat(typeof(int), function.Parameters.Count).ToArray()));

            symbol.ParameterTypes = Enumerable
                .Repeat(typeof(int), function.Parameters.Count)
                .ToList();
            context.Functions.Add(function.Name, symbol);
        }
    }
}
