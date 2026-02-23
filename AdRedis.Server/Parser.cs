namespace AdRedis.Server;

internal abstract record AstNode;
internal record SetCommandNode(string Key, string Value) : AstNode;
internal record GetCommandNode(string Key) : AstNode;
internal record TextNode(string Value) : AstNode;
internal record NumberNode(int Value) : AstNode;
internal record BooleanNode(bool Value) : AstNode;

public enum TokenType
{
  Text,
  Number,
  Eof
}

public abstract record Token(TokenType TokenType);
public record TextToken(string Value) : Token(TokenType.Text);
public record EofToken() : Token(TokenType.Eof);
public record NumberToken(int Value) : Token(TokenType.Number);

internal class Tokenizer(string input) // Also called lexer or scanner
{
  private int position = 0;

  public Token NextToken()
  {
    SkipWhitespace();
    if (position >= input.Length)
    {
      return new EofToken();
    }
    char current = input[position];
    if (char.IsDigit(current))
    {
      return ReadNumber();
    }
    else
    {
      return ReadText();
    }
  }

  private void SkipWhitespace()
  {
    while (position < input.Length && char.IsWhiteSpace(input[position]))
    {
      position++;
    }
  }

  private Token ReadText()
  {
    int start = position;
    while (position < input.Length && !char.IsWhiteSpace(input[position]))
    {
      position++;
    }
    string text = input.Substring(start, position - start);
    return new TextToken(text);
  }

  private Token ReadNumber()
  {
    int start = position;
    while (position < input.Length && char.IsDigit(input[position]))
    {
      position++;
    }
    string numberText = input.Substring(start, position - start);
    return new NumberToken(int.Parse(numberText));
  }
}

internal class Parser
{
  private readonly Tokenizer tokenizer;
  private Token currentToken;

  public Parser(string input)
  {
    tokenizer = new Tokenizer(input);
    currentToken = tokenizer.NextToken();
  }

  public AstNode Parse()
  {
    if (currentToken.TokenType == TokenType.Eof)
    {
      throw new Exception("No input to parse");
    }

    return currentToken switch
    {
      TextToken t when t.Value.Equals("set", StringComparison.OrdinalIgnoreCase) => ParseSet(),
      TextToken t when t.Value.Equals("get", StringComparison.OrdinalIgnoreCase) => ParseGet(),
      _ => throw new Exception($"Unknown command: {currentToken}")
    };
  }

  public string Evaluate()
  {
    try
    {
      var ast = Parse();
      var executor = new Executor();
      return ast switch
      {
        SetCommandNode setNode => executor.Execute(setNode),
        GetCommandNode getNode => executor.Execute(getNode),
        _ => throw new Exception($"Unknown AST node type: {ast}")
      };
    }
    catch (Exception ex)
    {
      return "-ERR Unknown command specified";
    }
  }

  private AstNode ParseSet()
  {
    Eat(TokenType.Text);
    var keyNode = ParseKey();
    var valueNode = ParseValue();
    return new SetCommandNode(((TextNode)keyNode).Value, valueNode switch
    {
      TextNode t => t.Value,
      NumberNode n => n.Value.ToString(),
      BooleanNode b => b.Value.ToString().ToLower(),
      _ => throw new Exception($"Unsupported value type: {valueNode.GetType()}")
    });
  }

  private AstNode ParseGet()
  {
    Eat(TokenType.Text);
    var keyNode = ParseKey();
    return new GetCommandNode(((TextNode)keyNode).Value);
  }

  private AstNode ParseKey()
  {
    if (currentToken.TokenType != TokenType.Text)
    {
      throw new Exception($"Expected key (text) but got {currentToken.TokenType}");
    }
    string key = ((TextToken)currentToken).Value;
    Eat(TokenType.Text);
    return new TextNode(key);

  }

  private AstNode ParseValue()
  {
    if (currentToken.TokenType == TokenType.Number)
    {
      var num = ((NumberToken)currentToken).Value;
      Eat(TokenType.Number);
      return new NumberNode(num);
    }
    if (currentToken.TokenType == TokenType.Text)
    {
      var textValue = ((TextToken)currentToken).Value;
      Eat(TokenType.Text);
      if (textValue.Equals("true", StringComparison.OrdinalIgnoreCase))
      {
        return new BooleanNode(true);
      }
      else if (textValue.Equals("false", StringComparison.OrdinalIgnoreCase))
      {
        return new BooleanNode(false);
      }
      else
      {
        return new TextNode(textValue);
      }
    }
    throw new Exception($"Unexpected token type: {currentToken.TokenType}");
  }

  private void Eat(TokenType tokenType)
  {
    if (currentToken.TokenType != tokenType)
    {
      throw new Exception($"Expected token of type {tokenType} but got {currentToken.TokenType}");
    }
    currentToken = tokenizer.NextToken();
  }
}
