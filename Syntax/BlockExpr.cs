public class BlockExpr : Expr
{
    public List<Expr> Statements { get; }

    public BlockExpr(List<Expr> statements)
    {
        Statements = statements;
    }
}
