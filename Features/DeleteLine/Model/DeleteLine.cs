using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.DeleteLine.Model;

/// <summary>Removing a line. Lines that used it keep its last value.</summary>
public static class DeleteLine
{
    public const string Done = "Line deleted. Lines that used it keep its last value.";

    /// <summary>False when the line doesn't exist (nothing changes, no undo step).</summary>
    public static bool Delete(SheetSession s, int id)
    {
        if (s.Sheet.Find(id) == null) return false;
        s.Snapshot();
        s.RemoveLine(id);
        return true;
    }
}
