using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.ClearSheet.Model;

/// <summary>Starting over with an empty sheet (Clear sheet, Start blank). Can be undone.</summary>
public static class ClearSheet
{
    public const string Done = "Sheet cleared.";

    /// <summary>False when the sheet is already empty (nothing changes, no undo step).</summary>
    public static bool Clear(SheetSession s)
    {
        if (s.Sheet.Lines.Count == 0 && !s.Sheet.Example) return false;
        s.Snapshot();
        s.Replace(new Sheet());
        return true;
    }
}
