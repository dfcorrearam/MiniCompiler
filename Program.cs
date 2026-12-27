using System.Reflection.Emit;
using System.Linq.Expressions;

var text = @"
func greet(a,b) { return a + b; }

print(greet(""hi "",""diego""));
";

// -------------------- LEXER (debug opcional) --------------------
var lexer = new Lexer(text);

Token t;
do
{
    t = lexer.NextToken();
    Console.WriteLine($"{t.Type} {t.Text}");
}
while (t.Type != TokenType.EOF);

// -------------------- PARSER --------------------
var context = new CompilationContext();
var parser = new Parser(new Lexer(text), context);

Console.WriteLine("Parsing...");
var program = parser.ParseProgram();

// -------------------- SEMANTIC ANALYSIS --------------------
Console.WriteLine("Semantic analysis...");

// registrar funciones primero
foreach (var stmt in program.Statements)
{
    if (stmt is FunctionDeclaration fd)
    {
        context.Functions[fd.Name] = new FunctionSymbol(
            fd.Name,
            fd.Parameters,
            null
        );
    }
}

var analyzer = new SemanticAnalyzer(context);
analyzer.Analyze(program);

// -------------------- MAIN METHOD --------------------
var mainMethod = new DynamicMethod(
    "Compute",
    typeof(void),
    Type.EmptyTypes
);

var mainIL = mainMethod.GetILGenerator();

Console.WriteLine("=== MAIN START ===");

var emitter = new ILGeneratorVisitor(mainIL, context);

// -------------------- COMPILE FUNCTIONS --------------------
Console.WriteLine("Generating functions...");

foreach (var stmt in program.Statements)
{
    if (stmt is FunctionDeclaration fd)
    {
        var method = new DynamicMethod(
            fd.Name,
            typeof(int),
            Enumerable.Repeat(typeof(int), fd.Parameters.Count).ToArray()
        );

        var il = method.GetILGenerator();
        
        var functionSymbols = new SymbolTable();
        
        var fnEmitter = new ILGeneratorVisitor(il, context);
        
        // registrar parámetros
		for (int i = 0; i < fd.Parameters.Count; i++)
		{
    		fnEmitter.Symbols.DeclareParameter(
        		fd.Parameters[i],
        		i);
		}
        

        foreach (var s in fd.Body.Statements)
            fnEmitter.EmitStatement(s);

        var signatureTypes =
    		context.Functions[fd.Name]
        		.ParameterTypes
        		.Concat(new[]
        		{
            		context.Functions[fd.Name].ReturnType
        		})
        		.ToArray();
        		
        Console.WriteLine(string.Join(",", signatureTypes.Select(t => t.Name)));
		
		Type delegateType = fd.Parameters.Count switch
		{
    		0 => typeof(Func<int>),
    		1 => typeof(Func<int, int>),
    		2 => typeof(Func<int, int, int>),
    		3 => typeof(Func<int, int, int, int>),
    		_ => throw new Exception("Too many parameters")
		};
		
		context.Functions[fd.Name].CompiledDelegate =
    		method.CreateDelegate(delegateType);
                
        context.Functions[fd.Name].Method = method;
    }
}

// -------------------- COMPILE MAIN --------------------
Console.WriteLine("Generating main...");

foreach (var stmt in program.Statements)
{
    if (stmt is not FunctionDeclaration)
    {
        emitter.EmitStatement(stmt, preserveValue: false);
    }
}

// return main
mainIL.Emit(OpCodes.Ret);

// -------------------- EXECUTION --------------------
var func = (Func<object>)mainMethod.CreateDelegate(typeof(Func<object>));

Console.WriteLine("Executing...");
func();
