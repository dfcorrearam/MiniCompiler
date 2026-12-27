public class CallExpr : Expr
{
    public string FunctionName { get; }
    public List<Expr> Arguments { get; }

    public CallExpr(string functionName, List<Expr> arguments)
    {
        FunctionName = functionName;
        Arguments = arguments;
    }
}
