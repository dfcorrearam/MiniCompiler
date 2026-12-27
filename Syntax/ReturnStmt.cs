public class ReturnStmt : Stmt
{
    public Expr Expression { get; }

    public ReturnStmt(Expr expression)
    {
        Expression = expression;
    }
}
