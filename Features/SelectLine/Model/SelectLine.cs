using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.SelectLine.Model;

/// <summary>Choosing which line you're working on, and where the next new line goes.</summary>
public static class SelectLine
{
    /// <summary>Makes a line current so typing continues at its end. False when the line doesn't exist.</summary>
    public static bool Select(SheetSession s, int id)
    {
        if (s.Sheet.Find(id) == null) return false;
        if (s.Current == id && s.Edit == null) return true;
        if (s.Current != id) s.CommitCurrent();
        s.Current = id; s.Edit = null; s.InsertAt = null;
        return true;
    }

    /// <summary>Clicking empty paper finishes the current line; with nothing selected it marks where the next line goes (on a 24px grid).</summary>
    public static void ClickPaper(SheetSession s, double x, double y)
    {
        bool had = s.Current != null;
        s.CommitCurrent();
        s.InsertAt = had ? null : (Math.Max(8, Math.Round((x - 12) / 24) * 24), Math.Max(8, Math.Round((y - 20) / 24) * 24));
    }

    /// <summary>Finishes the current line and forgets any chosen spot.</summary>
    public static void Escape(SheetSession s)
    {
        s.CommitCurrent();
        s.InsertAt = null;
    }
}
