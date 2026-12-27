public class PrintStmt : Stmt
{
    public Expr Expression { get; }

    public PrintStmt(Expr expression)
    {
        Expression = expression;
    }
}
