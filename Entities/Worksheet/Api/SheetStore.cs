using System.IO;
using System.Text.Json;
using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Entities.Worksheet.Api;

/// <summary>Saves the worksheet to sheet.json.</summary>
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

    /// <summary>The saved sheet, or null when there is none or it can't be read.</summary>
    public static Sheet? Load()
    {
        try { return File.Exists(FilePath) ? Deserialize(File.ReadAllText(FilePath)) : null; }
        catch { return null; }
    }

    /// <summary>Best effort: a failed save never interrupts the user.</summary>
    public static void Save(Sheet s)
    {
        try { Directory.CreateDirectory(DataDir); File.WriteAllText(FilePath, Serialize(s)); }
        catch { }
    }
}
