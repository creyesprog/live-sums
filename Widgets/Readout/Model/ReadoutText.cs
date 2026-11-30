using LiveSums.Entities.Worksheet.Model;
using LiveSums.Shared.Lib;

namespace LiveSums.Widgets.Readout.Model;

/// <summary>What the big readout above the keypad says.</summary>
public static class ReadoutText
{
    public const string Changing = "Changing a number · press = when done";
    public const string PickHint = "Click any result on the paper to use it here";
    public const string StartHint = "Type to start a new line, or click a result";
    public const string EmptyHint = "Type a number to begin";

    public static (string What, string Big) Describe(SheetSession s)
    {
        if (s.Edit is { } edit)
        {
            var k = s.Sheet.Find(edit.Id)?.Tokens.ElementAtOrDefault(edit.Ti);
            return (Changing, k != null ? Fmt.Typed(k.V) : "");
        }
        if (s.CurrentLine is Line c)
            return (string.IsNullOrEmpty(c.Label) ? PickHint : c.Label, s.Value(c.Id) is double v ? Fmt.Value(v) : "0");
        return (s.Sheet.Lines.Count > 0 ? StartHint : EmptyHint,
                s.Last is int l && s.Sheet.Find(l) != null ? Fmt.Value(s.Value(l)) : "");
    }
}
