using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;

namespace LiveSums.Entities.Worksheet.Model;

/// <summary>A number inside a line that is being changed in place.</summary>
public sealed class EditState
{
    public int Id { get; init; }
    public int Ti { get; init; }
    public bool Fresh { get; set; }   // the next digit replaces the number instead of extending it
}

/// <summary>
/// The worksheet being worked on, plus what is selected and the undo history.
/// Features change it; widgets draw it.
/// </summary>
public sealed class SheetSession
{
    public const int UndoLimit = 150;
    readonly List<string> history = new();

    public SheetSession(Sheet sheet) => Sheet = sheet;

    public Sheet Sheet { get; private set; }
    /// <summary>The line being typed into.</summary>
    public int? Current { get; internal set; }
    /// <summary>A number inside a line being changed.</summary>
    public EditState? Edit { get; internal set; }
    /// <summary>Where the next new line goes, chosen by clicking empty paper.</summary>
    public (double X, double Y)? InsertAt { get; internal set; }
    /// <summary>The most recently finished line; an operator typed next continues from it.</summary>
    public int? Last { get; internal set; }
    /// <summary>Where a new line goes when no spot was chosen. The canvas supplies one based on drawn heights.</summary>
    public Func<(double X, double Y)>? PlaceNext { get; set; }

    public bool CanUndo => history.Count > 0;
    public int UndoDepth => history.Count;
    public Line? CurrentLine => Current is int id ? Sheet.Find(id) : null;
    public double? Value(int id) => SheetMath.Evaluator(Sheet)(id);

    /// <summary>Records the sheet so the next change can be undone.</summary>
    public void Snapshot()
    {
        history.Add(SheetStore.Serialize(Sheet));
        if (history.Count > UndoLimit) history.RemoveAt(0);
    }

    /// <summary>Goes back to the last snapshot and deselects. False when there is nothing to undo.</summary>
    internal bool RestoreSnapshot()
    {
        if (history.Count == 0) return false;
        Sheet = SheetStore.Deserialize(history[^1]);
        history.RemoveAt(history.Count - 1);
        Current = null; Edit = null; InsertAt = null;
        if (Last is int l && Sheet.Find(l) == null) Last = null;
        return true;
    }

    /// <summary>Swaps in a different sheet and deselects everything.</summary>
    internal void Replace(Sheet sheet)
    {
        Sheet = sheet;
        Current = null; Edit = null; InsertAt = null; Last = null;
    }

    /// <summary>Adds an empty line at the chosen spot (or below the others) and makes it current.</summary>
    internal Line NewLine()
    {
        var (x, y) = Place();
        var c = new Line { Id = Sheet.NextId++, X = x, Y = y };
        Sheet.Lines.Add(c);
        Current = c.Id;
        return c;
    }

    (double X, double Y) Place()
    {
        if (InsertAt is { } p) { InsertAt = null; return p; }
        if (PlaceNext != null) return PlaceNext();
        return Sheet.Lines.Count == 0 ? (24, 24) : (24, Sheet.Lines.Max(l => l.Y) + 96);
    }

    /// <summary>Removes a line (no undo step) and forgets it if it was selected.</summary>
    internal void RemoveLine(int id)
    {
        Sheet.RemoveLineKeepingValue(id);
        if (Current == id) Current = null;
        if (Last == id) Last = null;
        if (Edit?.Id == id) Edit = null;
    }

    /// <summary>Finishes the current line. An empty line is removed.</summary>
    public void CommitCurrent()
    {
        if (CurrentLine is Line c)
        {
            if (c.Tokens.Count == 0) RemoveLine(c.Id);
            else Last = c.Id;
        }
        Current = null; Edit = null;
    }
}
