namespace LiveSums.Entities.Worksheet.Model;

/// <summary>One calculation on the worksheet, placed at X/Y on the paper.</summary>
public class Line
{
    public const int MaxLabelLength = 60;

    public int Id { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public string Label { get; set; } = "";
    public List<Token> Tokens { get; set; } = new();

    public Token? LastToken => Tokens.Count > 0 ? Tokens[^1] : null;

    /// <summary>True when the line is just one number (it then acts as its own result).</summary>
    public bool IsSingleNumber => Tokens.Count == 1 && Tokens[0].Kind == TokKind.Num;

    /// <summary>Before adding a value right after another value, adds × (so "2" then "(" gives "2 × (").</summary>
    public void EnsureOperand()
    {
        if (LastToken is { IsValueEnd: true }) Tokens.Add(Token.Op("×"));
    }

    public int OpenBrackets => Tokens.Count(t => t.Kind == TokKind.LParen) - Tokens.Count(t => t.Kind == TokKind.RParen);
}
