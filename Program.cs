var source = """
func suma(a, b) { return a + b; }
print(suma(2, 3));
print(suma("hola", " mundo"));
""";

MiniCompiler.CompileAndRun(source);
