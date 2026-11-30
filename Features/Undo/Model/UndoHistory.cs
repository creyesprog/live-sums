using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.Undo.Model;

/// <summary>Undo (button, Ctrl+Z, and the Undo link in messages).</summary>
public static class UndoHistory
{
    /// <summary>Goes back one step and deselects. False when there is nothing to undo.</summary>
    public static bool Undo(SheetSession s) => s.RestoreSnapshot();
}
