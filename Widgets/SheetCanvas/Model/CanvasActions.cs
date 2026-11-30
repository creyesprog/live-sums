using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.EditNumber.Model;
using LiveSums.Features.LinkResult.Model;
using LiveSums.Features.MoveIntoFormula.Model;
using LiveSums.Features.MoveLine.Model;

namespace LiveSums.Widgets.SheetCanvas.Model;

/// <summary>Canvas gestures that combine features.</summary>
public static class CanvasActions
{
    /// <summary>
    /// Clicking a number. A line that is only that number acts as its result: while typing another line it is linked there.
    /// Otherwise the number starts being changed.
    /// </summary>
    public static string? TapNumber(SheetSession s, int id, int ti)
    {
        var line = s.Sheet.Find(id);
        if (line == null) return null;
        if (line.IsSingleNumber && s.Current is int cu && cu != id && s.Edit == null) return LinkResult.Tap(s, id);
        EditNumber.Start(s, id, ti);
        return null;
    }

    /// <summary>
    /// Letting go of a dragged line. Over another line it moves into that formula (and goes back to its
    /// starting spot if that's refused); otherwise it stays where it was dropped.
    /// </summary>
    public static string? Drop(SheetSession s, int id, double origX, double origY, int? target)
    {
        if (target is int t)
        {
            MoveLine.ReturnTo(s, id, origX, origY);
            return MoveIntoFormula.Move(s, id, t, snapshot: false).Message;   // MoveLine.Start already took the snapshot
        }
        MoveLine.End(s, id);
        return null;
    }
}
