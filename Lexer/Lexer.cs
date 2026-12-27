public class Lexer
{
	private readonly string _text;
	private int _pos;
	
	public Lexer(string text)
	{
		_text = text;
	}
	
	public Token NextToken()
	{
    	Console.WriteLine($"LEX POS: {_pos}");
	
    	// skip whitespace
    	while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
        	_pos++;
	
    	if (_pos >= _text.Length)
        	return new Token(TokenType.EOF, "");
	
    	char c = _text[_pos];
	
    	Console.WriteLine($"CHAR: {c}");
	
    	// numbers
    	if (char.IsDigit(c))
    	{
        	int start = _pos;
	
        	while (_pos < _text.Length && char.IsDigit(_text[_pos]))
            	_pos++;
	
        	string number = _text.Substring(start, _pos - start);
        	return new Token(TokenType.Number, number);
    	}
    	
    	// strings
		if (c == '"')
		{
    		_pos++; // consumir apertura "
		
    		int start = _pos;
		
    		while (_pos < _text.Length && _text[_pos] != '"')
    		{
        		_pos++;
    		}
		
    		string text =
        		_text.Substring(start, _pos - start);
		
    		// consumir cierre "
    		if (_pos < _text.Length && _text[_pos] == '"')
    		{
        		_pos++;
    		}
		
    		return new Token(TokenType.String, text);
		}
	
    	// identifiers
    	if (char.IsLetter(c))
    	{
        	int start = _pos;
	
        	while (_pos < _text.Length && char.IsLetterOrDigit(_text[_pos]))
            	_pos++;
	
        	string text = _text.Substring(start, _pos - start);
	
        	if (text == "if")
            	return new Token(TokenType.If, text);
	
        	if (text == "else")
            	return new Token(TokenType.Else, text);
            	
            if (text == "while")
            	return new Token(TokenType.While, text);
            	
            if (text == "print")
    			return new Token(TokenType.Print, text);
    			
    		if (text == "func")
    			return new Token(TokenType.Func, text);
    			
    		if (text == "return")
    			return new Token(TokenType.Return, text);
	
        	return new Token(TokenType.Identifier, text);
    	}
    	
    	if (c == '>')
		{
    		_pos++;
    		if (_pos < _text.Length && _text[_pos] == '=')
    		{
        		_pos++;
        		return new Token(TokenType.GreaterEq, ">=");
    		}
    		return new Token(TokenType.Greater, ">");
		}
		
		if (c == '<')
		{
    		_pos++;
    		if (_pos < _text.Length && _text[_pos] == '=')
    		{
        		_pos++;
        		return new Token(TokenType.LessEq, "<=");
    		}
    		return new Token(TokenType.Less, "<");
		}
		
		if (c == '=')
		{
    		_pos++;
    		if (_pos < _text.Length && _text[_pos] == '=')
    		{
        		_pos++;
        		return new Token(TokenType.EqualsEquals, "==");
    		}
    		return new Token(TokenType.Equals, "="); // asignación
		}
		
		if (c == '&')
		{
    		_pos++;
		
    		if (_pos < _text.Length && _text[_pos] == '&')
    		{
        		_pos++;
        		return new Token(TokenType.AndAnd, "&&");
    		}
		
    		throw new Exception("Unexpected '&'");
		}

		if (c == '|')
		{
    		_pos++;
		
    		if (_pos < _text.Length && _text[_pos] == '|')
    		{
        		_pos++;
        		return new Token(TokenType.OrOr, "||");
    		}
		
    		throw new Exception("Unexpected '|'");
		}
		
		if (c == '!')
		{
    		_pos++;
    		return new Token(TokenType.Bang, "!");
		}
			
    	_pos++;
	
    	return c switch
    	{
        	'+' => new Token(TokenType.Plus, "+"),
        	'-' => new Token(TokenType.Minus, "-"),
        	'*' => new Token(TokenType.Star, "*"),
        	'/' => new Token(TokenType.Slash, "/"),
        	'(' => new Token(TokenType.LParen, "("),
        	')' => new Token(TokenType.RParen, ")"),
        	'=' => new Token(TokenType.Equals, "="),
        	';' => new Token(TokenType.Semicolon, ";"),
        	'{' => new Token(TokenType.LBrace, "{"),
        	'}' => new Token(TokenType.RBrace, "}"),
        	',' => new Token(TokenType.Comma, ","),	
        	_ => throw new Exception($"Unexpected char {c}")
    	};
	}		
}
