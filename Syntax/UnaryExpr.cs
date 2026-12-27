public class UnaryExpr : Expr
{
    public Token Operator { get; }
    public Expr Right { get; }

    public UnaryExpr(Token op, Expr right)
    {
        Operator = op;
        Right = right;
    }
}
