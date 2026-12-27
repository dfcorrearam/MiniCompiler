public class Parser
{
    private readonly Lexer _lexer;
    
    private Token _current;
    private Token _peek;
    private readonly CompilationContext _context;

    public Parser(Lexer lexer, CompilationContext context)
    {
        _lexer = lexer;
        _context = context;
        
        _current = _lexer.NextToken();
        _peek = _lexer.NextToken();
    }
    
    public BlockStmt ParseProgram()
	{
    	var statements = new List<Stmt>();
	
    	while (_current.Type != TokenType.EOF)
    	{
        	Console.WriteLine($"TOKEN: {_current.Type}");
        	var stmt = ParseStatement();
        	statements.Add(stmt);
	
        	// solo consumir ';' si existe
        	if (_current.Type == TokenType.Semicolon)
            	Next();
    	}
	
    	return new BlockStmt(statements);
	}
	
	public Expr ParseExpression()
	{
		return ParseOr();
	}
    
    public Expr ParseAddSub()
	{
    	var left = ParseTerm();
	
    	while (_current.Type == TokenType.Plus || _current.Type == TokenType.Minus)
    	{
        	var op = _current;
        	Next();
	
        	var right = ParseTerm();
        	left = new BinaryExpr(left, op, right);
    	}
	
    	return left;
	}
	
	private Expr ParseComparison()
	{
    	var left = ParseAddSub(); // o ParseTerm según tu precedencia
	
    	while (_current.Type == TokenType.Greater || _current.Type == TokenType.Less ||
           	_current.Type == TokenType.GreaterEq || _current.Type == TokenType.LessEq ||
           	_current.Type == TokenType.EqualsEquals)
    	{
        	var op = _current;
        	Next();
        	var right = ParseAddSub();
        	left = new BinaryExpr(left, op, right);
    	}
	
    	return left;
	}
	
	private string ConsumeIdentifier()
    {
        if (_current.Type != TokenType.Identifier)
            throw new Exception("Expected identifier");

        var name = _current.Text;
        Next();

        return name;
    }
    
    private void ConsumeEquals()
    {
        if (_current.Type != TokenType.Equals)
            throw new Exception("Expected '='");

        Next();
    }

    private void Next()
    {
        _current = _peek;
        _peek = _lexer.NextToken();
    }
    
    private Expr ParsePrimary()
	{
    	if (_current.Type == TokenType.Number)
    	{
        	int value = int.Parse(_current.Text);
        	Next();
        	return new NumberExpr(value);
    	}
    	
    	if (_current.Type == TokenType.String)
		{
    		var text = _current.Text;
		
    		Next();
		
    		return new StringExpr(text);
		}
	
		//assignment: x = expression
    	if (_current.Type == TokenType.Identifier && _peek.Type == TokenType.Equals)
		{
    		var name = ConsumeIdentifier();
    		ConsumeEquals();
		
    		var value = ParseAddSub();
		
    		return new AssignmentExpr(name, value);
		}
		
		if (_current.Type == TokenType.Identifier && _peek.Type == TokenType.LParen)
		{
    		var functionName = _current.Text;
		
    		Next(); // identifier
    		Next(); // (
		
    		var arguments = new List<Expr>();
		
    		if (_current.Type != TokenType.RParen)
    		{
        		do
        		{
            		arguments.Add(ParseExpression());
		
            		if (_current.Type == TokenType.Comma)
                		Next();
            		else
                		break;
		
        		} while (true);
    		}
		
    		if (_current.Type != TokenType.RParen)
        		throw new Exception("Expected ')'");
		
    		Next();
		
    		return new CallExpr(functionName, arguments);
		}
	
		// variable usage
		if (_current.Type == TokenType.Identifier)
		{
			var name = _current.Text;
            Next();

            return new VariableExpr(name);
		}
		
    	if (_current.Type == TokenType.LParen)
    	{
        	Next();		
	
        	var expr = ParseAddSub();
	
        	if (_current.Type != TokenType.RParen)
            	throw new Exception("Expected ')'");
	
        	Next();
	
        	return expr;
    	}
	
    	throw new Exception("Unexpected token");
	}
	
	private Expr ParseTerm()
	{
    	var left = ParseUnary();
	
    	while (_current.Type == TokenType.Star ||
           	_current.Type == TokenType.Slash)
    	{
        	var op = _current;
        	Next();
	
        	var right = ParseUnary();
	
        	left = new BinaryExpr(left, op, right);
    	}
	
    	return left;
	}
	
	private Expr ParseAnd()
	{
    	var left = ParseComparison();
	
    	while (_current.Type == TokenType.AndAnd)
    	{
        	var op = _current;
        	Next();
	
        	var right = ParseComparison();
	
        	left = new BinaryExpr(left, op, right);
    	}
	
    	return left;
	}
	
	private Expr ParseOr()
	{
    	var left = ParseAnd();
	
    	while (_current.Type == TokenType.OrOr)
    	{
        	var op = _current;
        	Next();
	
        	var right = ParseAnd();
	
        	left = new BinaryExpr(left, op, right);
    	}
	
    	return left;
	}
	
	private Stmt ParseStatement()
	{
    	if (_current.Type == TokenType.LBrace)
        	return ParseBlock();
	
    	if (_current.Type == TokenType.If)
        	return ParseIfStatement();
	
    	if (_current.Type == TokenType.While)
        	return ParseWhileStatement();
	
    	if (_current.Type == TokenType.Print)
        	return ParsePrintStatement();
        	
        if (_current.Type == TokenType.Func)
    		return ParseFunctionDeclaration();
    		
    	if (_current.Type == TokenType.Return)
    		return ParseReturnStatement();
	
    	var expr = ParseExpression();
	
    	return new ExpressionStmt(expr);
	}
	
	private BlockStmt ParseBlock()
	{
    	Next(); // consumir {
	
    	var statements = new List<Stmt>();
	
    	while (_current.Type != TokenType.RBrace)
    	{
        	var stmt = ParseStatement();
        	statements.Add(stmt);
	
        	if (_current.Type == TokenType.Semicolon)
            	Next();
        	else if (_current.Type != TokenType.RBrace)
            	throw new Exception("Expected ';' or '}'");
    	}
	
    	Next(); // consumir }
	
    	return new BlockStmt(statements);
	}
	
	private Stmt ParseIfStatement()
	{
    	Next(); // consumir 'if'
	
    	if (_current.Type != TokenType.LParen)
        	throw new Exception("Expected '(' after 'if'");
    	Next(); // consumir '('
	
    	var condition = ParseExpression();
	
    	if (_current.Type != TokenType.RParen)
        	throw new Exception("Expected ')' after if condition");
    	Next(); // consumir ')'
	
    	var thenBranch = ParseStatement(); // puede ser bloque o statement simple
	
    	Stmt? elseBranch = null;
    	if (_current.Type == TokenType.Else)
    	{
        	Next(); // consumir 'else'
        	elseBranch = ParseStatement();
    	}
	
    	return new IfStmt(condition, thenBranch, elseBranch);
	}
	
	private Stmt ParseWhileStatement()
	{
    	Next(); // consumir 'while'
	
    	if (_current.Type != TokenType.LParen)
        	throw new Exception("Expected '(' after while");
	
    	Next(); // consumir '('
	
    	var condition = ParseExpression();
	
    	if (_current.Type != TokenType.RParen)
        	throw new Exception("Expected ')' after condition");
	
    	Next(); // consumir ')'
	
    	var body = ParseStatement();
	
    	return new WhileStmt(condition, body);
	}
	
	private Expr ParseUnary()
	{
    	if (_current.Type == TokenType.Bang)
    	{
        	var op = _current;
        	Next();
	
        	var right = ParseUnary();
	
        	return new UnaryExpr(op, right);
    	}
	
    	return ParsePrimary();
	}
	
	private Stmt ParsePrintStatement()
	{
    	Next(); // consumir 'print'
	
    	if (_current.Type != TokenType.LParen)
        	throw new Exception("Expected '(' after print");
	
    	Next(); // consumir '('
	
    	var expr = ParseExpression();
	
    	if (_current.Type != TokenType.RParen)
        	throw new Exception("Expected ')' after print");
	
    	Next(); // consumir ')'
	
    	return new PrintStmt(expr);
	}
	
	private Stmt ParseFunctionDeclaration()
	{
    	Next(); // consumir func
	
    	var name = ConsumeIdentifier();
	
    	if (_current.Type != TokenType.LParen)
        	throw new Exception("Expected '('");
	
    	Next();
	
    	var parameters = new List<string>();
	
    	if (_current.Type != TokenType.RParen)
    	{
        	do
        	{
            	parameters.Add(ConsumeIdentifier());
	
            	if (_current.Type == TokenType.Comma)
                	Next();
            	else
                	break;
	
        	} while (true);
    	}
	
    	if (_current.Type != TokenType.RParen)
        	throw new Exception("Expected ')'");
	
    	Next();
	
    	var body = ParseBlock();
	
    	return new FunctionDeclaration(name, parameters, body);
	}
	
	private Stmt ParseReturnStatement()
	{
    	Next(); // consumir return
	
    	var expr = ParseExpression();
	
    	return new ReturnStmt(expr);
	}
}
