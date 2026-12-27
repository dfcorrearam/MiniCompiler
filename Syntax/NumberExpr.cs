public class NumberExpr : Expr
{
	public int Value { get; }
	
	public NumberExpr(int value)
	{
		Value = value;
	}	
}
