public class FunctionDeclaration : Stmt
{
    public string Name { get; }
    public List<string> Parameters { get; }
    public BlockStmt Body { get; }

    public FunctionDeclaration(
        string name,
        List<string> parameters,
        BlockStmt body)
    {
        Name = name;
        Parameters = parameters;
        Body = body;
    }
}
