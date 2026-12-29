using System.Reflection.Emit;

public class FunctionSpecialization
{
    public FunctionSymbol Function { get; }

    public List<Type> ParameterTypes { get; }

    public Type ReturnType { get; set; } = typeof(int);

    public bool HasInferredReturnType { get; set; }

    public DynamicMethod? Method { get; set; }

    public bool IsAnalyzing { get; set; }

    public bool IsAnalyzed { get; set; }

    public FunctionSpecialization(FunctionSymbol function, List<Type> parameterTypes)
    {
        Function = function;
        ParameterTypes = parameterTypes;
    }
}
