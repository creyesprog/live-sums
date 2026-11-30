using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.MoveLine.Model;

/// <summary>Dragging a line to a new spot on the paper. A whole drag undoes in one step.</summary>
public static class MoveLine
{
    public const double Snap = 4;
    public const double MinEdge = 4;

    public static void Start(SheetSession s) => s.Snapshot();

    /// <summary>Moves the line while dragging, keeping it on the paper. False when the line doesn't exist.</summary>
    public static bool To(SheetSession s, int id, double x, double y)
    {
        if (s.Sheet.Find(id) is not Line l) return false;
        l.X = Math.Max(MinEdge, x); l.Y = Math.Max(MinEdge, y);
        return true;
    }

    /// <summary>Lets go: snaps the line to a 4px grid.</summary>
    public static bool End(SheetSession s, int id)
    {
        if (s.Sheet.Find(id) is not Line l) return false;
        l.X = Math.Round(l.X / Snap) * Snap; l.Y = Math.Round(l.Y / Snap) * Snap;
        return true;
    }

    /// <summary>Puts the line back where the drag started.</summary>
    public static bool ReturnTo(SheetSession s, int id, double x, double y)
    {
        if (s.Sheet.Find(id) is not Line l) return false;
        l.X = x; l.Y = y;
        return true;
    }
}
