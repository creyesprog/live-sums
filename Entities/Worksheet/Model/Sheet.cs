using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Shared.Lib;

namespace LiveSums.Entities.Worksheet.Model;

/// <summary>All lines on the paper. This is what gets saved.</summary>
public class Sheet
{
    public bool Example { get; set; }
    public int NextId { get; set; } = 1;
    public List<Line> Lines { get; set; } = new();

    public Line? Find(int id) => Lines.FirstOrDefault(l => l.Id == id);

    /// <summary>Removes a line. Lines that linked to it keep its last value as a plain number (0 if it had an error).</summary>
    public void RemoveLineKeepingValue(int id)
    {
        var v = SheetMath.Evaluator(this)(id);
        string frozen = v is double d && !Fmt.IsError(d) ? Fmt.Plain(d) : "0";
        foreach (var c in Lines)
            for (int i = 0; i < c.Tokens.Count; i++)
                if (c.Tokens[i].Kind == TokKind.Ref && c.Tokens[i].Id == id) c.Tokens[i] = Token.Num(frozen);
        Lines.RemoveAll(c => c.Id == id);
    }

    /// <summary>The salary breakdown shown on first launch.</summary>
    public static Sheet CreateExample()
    {
        Line L(int id, double x, double y, string label, params Token[] t) => new() { Id = id, X = x, Y = y, Label = label, Tokens = t.ToList() };
        return new Sheet
        {
            Example = true,
            NextId = 7,
            Lines =
            {
                L(1, 24, 24,  "Hourly rate", Token.Num("48")),
                L(2, 216, 24, "Hours per week", Token.Num("37.5")),
                L(3, 24, 128, "Weekly pay", Token.Ref(1), Token.Op("×"), Token.Ref(2)),
                L(4, 24, 232, "Yearly, 48 working weeks", Token.Ref(3), Token.Op("×"), Token.Num("48")),
                L(5, 24, 336, "Income tax at 22%", Token.Ref(4), Token.Op("×"), Token.Num("22"), Token.Pct()),
                L(6, 24, 440, "Take-home per month", Token.LP(), Token.Ref(4), Token.Op("−"), Token.Ref(5), Token.RP(), Token.Op("÷"), Token.Num("12")),
            }
        };
    }
}
