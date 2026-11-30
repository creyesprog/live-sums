using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.LinkResult.Model;

/// <summary>Clicking a line's result to use it in another line, linked so it stays up to date.</summary>
public static class LinkResult
{
    /// <summary>True when clicking line <paramref name="id"/>'s result would add it to the current line.</summary>
    public static bool CanPick(SheetSession s, int id) =>
        s.Current is int c && c != id && s.Sheet.Find(id) != null && !SheetMath.DependsOn(s.Sheet, id, c);

    /// <summary>
    /// Adds a link to line <paramref name="id"/> to the current line, or starts a new line from it when none is current.
    /// Returns a message when refused.
    /// </summary>
    public static string? Tap(SheetSession s, int id)
    {
        s.Edit = null;
        if (s.Current == id || s.Sheet.Find(id) == null) return null;
        if (s.CurrentLine is Line c)
        {
            if (SheetMath.DependsOn(s.Sheet, id, c.Id)) return "That line already uses this one, so it can't loop back.";
            s.Snapshot();
            c.EnsureOperand();
            c.Tokens.Add(Token.Ref(id));
        }
        else
        {
            s.Snapshot();
            s.NewLine().Tokens.Add(Token.Ref(id));
        }
        return null;
    }
}
