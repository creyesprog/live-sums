using System.Text.Json.Serialization;

namespace LiveSums.Entities.Worksheet.Model;

public enum TokKind { Num, Op, Ref, LParen, RParen, Pct }

/// <summary>One piece of a line's formula: a number, an operator, a link to another line, a bracket or %.</summary>
public class Token
{
    public TokKind Kind { get; set; }
    public string V { get; set; } = "";   // number text ("-12.5") or operator ("+ − × ÷ ^")
    public int Id { get; set; }           // linked line id (Kind == Ref)
    public string? Note { get; set; }     // label of a line that was moved into this formula

    public static Token Num(string v) => new() { Kind = TokKind.Num, V = v };
    public static Token Op(string v) => new() { Kind = TokKind.Op, V = v };
    public static Token Ref(int id) => new() { Kind = TokKind.Ref, Id = id };
    public static Token LP() => new() { Kind = TokKind.LParen };
    public static Token RP() => new() { Kind = TokKind.RParen };
    public static Token Pct() => new() { Kind = TokKind.Pct };

    public Token Clone() => new() { Kind = Kind, V = V, Id = Id, Note = Note };

    /// <summary>True when the formula could end after this token.</summary>
    [JsonIgnore]
    public bool IsValueEnd => Kind is TokKind.Num or TokKind.Ref or TokKind.RParen or TokKind.Pct;

    /// <summary>Adds a digit or point to a number: one point at most, 15 digits at most, a lone 0 is replaced.</summary>
    public void AppendDigit(string key)
    {
        if (key == "." && V.Contains('.')) return;
        if (V.Replace("-", "").Replace(".", "").Length >= 15) return;
        if (V == "0" && key != ".") V = key;
        else if (V == "-0" && key != ".") V = "-" + key;
        else V += key;
    }
}
