using System.Reflection.Emit;

public class CompilationContext
{
    public Dictionary<string, FunctionSymbol> Functions { get; }
        = new();

    public FunctionSpecialization GetOrCreateSpecialization(
        string functionName,
        IReadOnlyList<Type> parameterTypes)
    {
        if (!Functions.TryGetValue(functionName, out var function))
            throw new Exception($"Undefined function '{functionName}'");

        var signature = string.Join(
            "|",
            parameterTypes.Select(type => type.AssemblyQualifiedName));

        if (!function.Specializations.TryGetValue(signature, out var specialization))
        {
            specialization = new FunctionSpecialization(
                function,
                parameterTypes.ToList());
            function.Specializations.Add(signature, specialization);
        }

        return specialization;
    }
}
