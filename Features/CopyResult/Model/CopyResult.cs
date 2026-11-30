using LiveSums.Entities.Worksheet.Model;
using LiveSums.Shared.Lib;

namespace LiveSums.Features.CopyResult.Model;

/// <summary>Copying a line's result as a plain number.</summary>
public static class CopyResult
{
    public const string NothingToCopy = "Nothing to copy yet.";
    public const string ClipboardBusy = "The clipboard is busy. Try again.";

    /// <summary>The text to copy, e.g. "570000", or null when the line has no usable result.</summary>
    public static string? TextFor(SheetSession s, int id) =>
        s.Sheet.Find(id) != null && s.Value(id) is double d && !Fmt.IsError(d) ? Fmt.Plain(d) : null;

    /// <summary>Copies through <paramref name="setClipboard"/> and returns the message to show.</summary>
    public static string Copy(SheetSession s, int id, Action<string> setClipboard)
    {
        if (TextFor(s, id) is not string text) return NothingToCopy;
        try { setClipboard(text); }
        catch { return ClipboardBusy; }
        return "Copied " + Fmt.Value(s.Value(id));
    }
}
