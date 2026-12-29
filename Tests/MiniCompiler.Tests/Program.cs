var tests = new (string Name, Action Run)[]
{
    ("calls an integer function", () =>
        AssertOutput(
            "func suma(a, b) { return a + b; } print(suma(2, 3));",
            "5")),
    ("specializes one function for integers and strings", () =>
        AssertOutput(
            "func suma(a, b) { return a + b; } print(suma(2, 3)); print(suma(\"hola\", \" mundo\"));",
            "5",
            "hola mundo")),
    ("passes string-specialized calls through another function", () =>
        AssertOutput(
            "func suma(a, b) { return a + b; } func combinar(a, b) { return suma(a, b); } print(combinar(\"hola\", \" mundo\"));",
            "hola mundo")),
    ("rejects mixed argument types for overloaded addition", () =>
        AssertError(
            "func suma(a, b) { return a + b; } print(suma(2, \"texto\"));",
            "right operand of '+' must be an integer")),
    ("allows calls before a function declaration", () =>
        AssertOutput(
            "print(suma(2, 3)); func suma(a, b) { return a + b; }",
            "5")),
    ("emits greater-than-or-equal and less-than-or-equal", () =>
        AssertOutput(
            "print(3 >= 3); print(2 <= 3);",
            "1",
            "1")),
    ("prints string literals and concatenations", () =>
        AssertOutput(
            "print(\"hello \" + \"compiler\");",
            "hello compiler")),
    ("concatenates and prints string variables", () =>
        AssertOutput(
            "saludo = \"hello\"; nombre = \"compiler\"; saludo = saludo + \" \"; print(saludo + nombre);",
            "hello compiler")),
    ("rejects assigning a string to an integer variable", () =>
        AssertError(
            "valor = 1; valor = \"texto\";",
            "Cannot assign String to Int32 variable 'valor'")),
    ("allows a block-local variable inside its block", () =>
        AssertOutput(
            "{ temporal = 7; print(temporal); }",
            "7")),
    ("does not expose a block-local variable outside its block", () =>
        AssertError(
            "{ temporal = 7; } print(temporal);",
            "Undefined variable 'temporal'")),
    ("does not expose variables from a conditional block", () =>
        AssertError(
            "if (1) { temporal = 7; } print(temporal);",
            "Undefined variable 'temporal'")),
    ("does not expose variables from a function-local block", () =>
        AssertError(
            "func leer() { { temporal = 7; }; return temporal; } print(leer());",
            "Undefined variable 'temporal'")),
    ("keeps assignments to outer variables visible after a block", () =>
        AssertOutput(
            "valor = 1; { valor = 2; } print(valor);",
            "2")),
    ("rejects a wrong number of arguments", () =>
        AssertError(
            "func suma(a, b) { return a + b; } print(suma(2));",
            "expects 2 arguments, got 1")),
    ("rejects strings passed to an integer-only function", () =>
        AssertError(
            "func resta(a, b) { return a - b; } print(resta(\"2\", 3));",
            "left operand of '-' must be an integer, got String")),
    ("rejects assignments to parameters before code generation", () =>
        AssertError(
            "func cambia(a) { a = 2; return a; } print(cambia(1));",
            "Cannot assign to parameter 'a'")),
    ("rejects functions without a return on every path", () =>
        AssertError(
            "func parcial(a) { if (a) { return 1; } }",
            "must return a value on every path"))
};

var failures = new List<string>();
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failures.Add($"{name}: {exception.Message}");
        Console.WriteLine($"FAIL {name}: {exception.Message}");
    }
}

if (failures.Count > 0)
    throw new Exception($"{failures.Count} of {tests.Length} tests failed");

static void AssertOutput(string source, params string[] expected)
{
    var originalOutput = Console.Out;
    using var output = new StringWriter();
    try
    {
        Console.SetOut(output);
        MiniCompiler.CompileAndRun(source);
    }
    finally
    {
        Console.SetOut(originalOutput);
    }

    var actual = output.ToString()
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    if (!actual.SequenceEqual(expected))
    {
        throw new Exception(
            $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");
    }
}

static void AssertError(string source, string expectedMessage)
{
    try
    {
        MiniCompiler.CompileAndRun(source);
    }
    catch (Exception exception) when (exception.Message.Contains(expectedMessage))
    {
        return;
    }

    throw new Exception($"Expected error containing '{expectedMessage}'");
}
