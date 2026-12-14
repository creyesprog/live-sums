using LiveSums.Entities.Worksheet.Api;

namespace LiveSums.Pages.Calculator.Model;

/// <summary>What to tell the user when their saved sheet couldn't be opened.</summary>
public static class SheetNotice
{
    /// <summary>The message, or null when nothing went wrong.</summary>
    public static string? For(LoadResult saved) => saved.Problem switch
    {
        LoadProblem.Damaged =>
            $"Your saved sheet was damaged and couldn't be opened. A copy of it was kept at {saved.CopyPath}",
        LoadProblem.DamagedNotCopied =>
            "Your saved sheet is damaged, and a copy couldn't be made. The file was left as it is, so nothing you do now will be saved.",
        LoadProblem.Unreadable =>
            "Your saved sheet couldn't be opened. Another program may be using it. The file was left as it is, so nothing you do now will be saved. Close Live Sums and open it again.",
        _ => null,
    };
}
