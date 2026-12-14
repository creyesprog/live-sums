using System.IO;
using System.Text.Json;
using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Entities.Worksheet.Api;

/// <summary>Why a saved sheet couldn't be opened.</summary>
public enum LoadProblem
{
    None,
    /// <summary>It was damaged; a copy was kept, so saving over it is safe.</summary>
    Damaged,
    /// <summary>It was damaged and no copy could be made, so it must not be saved over.</summary>
    DamagedNotCopied,
    /// <summary>It couldn't be read, e.g. another program has it open. It may be fine, so it must not be saved over.</summary>
    Unreadable,
}

/// <summary>What opening the saved sheet gave. <paramref name="Sheet"/> is null when there is none or it couldn't be opened.</summary>
public sealed record LoadResult(Sheet? Sheet, LoadProblem Problem = LoadProblem.None, string? CopyPath = null)
{
    /// <summary>False when saving would destroy a sheet that is still in the file.</summary>
    public bool CanSave => Problem is LoadProblem.None or LoadProblem.Damaged;
}

/// <summary>Saves the worksheet to sheet.json, and never loses one it can't open.</summary>
public static class SheetStore
{
    /// <summary>Folder holding sheet.json. Set LIVESUMS_DATA_DIR to keep test runs away from your real sheet.</summary>
    public static string DataDir { get; set; } =
        Environment.GetEnvironmentVariable("LIVESUMS_DATA_DIR") is { Length: > 0 } d
            ? d
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiveSums");

    public static string FilePath => Path.Combine(DataDir, "sheet.json");

    /// <summary>
    /// Where the app saved before it was renamed from Threadline. Null when LIVESUMS_DATA_DIR is set,
    /// so test and trial runs never read the real sheet.
    /// </summary>
    public static string? LegacyDataDir { get; set; } =
        Environment.GetEnvironmentVariable("LIVESUMS_DATA_DIR") is { Length: > 0 }
            ? null
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Threadline");

    /// <summary>
    /// Copies the sheet saved under the old name (Threadline) into the new folder, once.
    /// Never overwrites an existing Live Sums sheet and never deletes the old file. True when it copied.
    /// </summary>
    public static bool MigrateLegacy()
    {
        try
        {
            if (LegacyDataDir == null || File.Exists(FilePath)) return false;
            var old = Path.Combine(LegacyDataDir, "sheet.json");
            if (!File.Exists(old)) return false;
            Directory.CreateDirectory(DataDir);
            File.Copy(old, FilePath);
            return true;
        }
        catch { return false; }
    }

    public static string Serialize(Sheet s) => JsonSerializer.Serialize(s);
    public static Sheet Deserialize(string json) => JsonSerializer.Deserialize<Sheet>(json) ?? new Sheet();

    const int ReadTries = 10, SaveTries = 5;

    /// <summary>The pause between tries (in milliseconds) while the file is in use. Tests replace it.</summary>
    internal static Action<int> WaitToRetry { get; set; } = Thread.Sleep;

    /// <summary>
    /// Opens the saved sheet. A file in use is tried again for about a second. A damaged one is copied
    /// to sheet.damaged-(time).json first. Don't save when the result's CanSave is false.
    /// </summary>
    public static LoadResult Load()
    {
        string? json = null;
        for (int i = 1; json == null; i++)
        {
            if (!File.Exists(FilePath)) return new(null);
            try { json = File.ReadAllText(FilePath); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (i == ReadTries) return new(null, LoadProblem.Unreadable);
                WaitToRetry(100);
            }
        }

        try
        {
            var sheet = Deserialize(json);
            if (IsComplete(sheet)) return new(sheet);
        }
        catch (JsonException) { }

        return KeepCopy() is string copy ? new(null, LoadProblem.Damaged, copy) : new(null, LoadProblem.DamagedNotCopied);
    }

    /// <summary>False when parts are missing that the app can't do without, which valid JSON doesn't rule out.</summary>
    static bool IsComplete(Sheet s) =>
        s.Lines != null && s.Lines.All(l => l?.Tokens != null && l.Tokens.All(t => t?.V != null));

    /// <summary>Copies the damaged file beside the original, never over an earlier copy. Null when it can't.</summary>
    static string? KeepCopy()
    {
        try
        {
            string name = Path.Combine(DataDir, $"sheet.damaged-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}");
            string copy = name + ".json";
            for (int n = 2; File.Exists(copy); n++) copy = $"{name}-{n}.json";
            File.Copy(FilePath, copy);
            return copy;
        }
        catch { return null; }
    }

    /// <summary>
    /// Best effort: a failed save never interrupts the user. Writes a separate file and swaps it in,
    /// so a save cut short leaves the previous sheet whole.
    /// </summary>
    public static void Save(Sheet s)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            string temp = FilePath + ".tmp";
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, s);
                file.Flush(flushToDisk: true);   // on disk before it replaces the old one
            }
            SwapIn(temp);
        }
        catch { }
    }

    /// <summary>
    /// Puts the finished file in place of the old one. A plain move can't replace a file another program
    /// (a backup or virus scan) is reading, but File.Replace usually can, and a scan is soon over.
    /// </summary>
    static void SwapIn(string temp)
    {
        for (int i = 1; ; i++)
        {
            try { File.Move(temp, FilePath, overwrite: true); return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

            try { File.Replace(temp, FilePath, null); return; }
            catch (Exception e) when (i < SaveTries && (e is IOException or UnauthorizedAccessException)) { WaitToRetry(20); }
        }
    }
}
