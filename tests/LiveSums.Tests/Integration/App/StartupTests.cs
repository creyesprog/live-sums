using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Tests.Support;
using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Integration;

/// <summary>App startup against real (temporary) folders.</summary>
public class StartupTests
{
    /// <summary>Runs with empty "new" and "old" save folders, then restores the test folders.</summary>
    static void WithFolders(Action<string> test)
    {
        var root = Path.Combine(TestFolders.DataDir, "startup-" + Guid.NewGuid().ToString("N"));
        string oldDir = Path.Combine(root, "Threadline");
        Directory.CreateDirectory(oldDir);
        SheetStore.DataDir = Path.Combine(root, "LiveSums");
        SheetStore.LegacyDataDir = oldDir;
        try { test(oldDir); }
        finally { TestFolders.Redirect(); }
    }

    public class Positive
    {
        [Fact]
        public void Startup_brings_over_the_sheet_saved_before_the_rename() => WithFolders(oldDir =>
        {
            File.WriteAllText(Path.Combine(oldDir, "sheet.json"), SheetStore.Serialize(Blank(ArcStaffLines())));
            Assert.True(App.PrepareSaveFolder());
            Assert.Equal("Arc Staff", SheetStore.Load().Sheet!.Lines[0].Label);
        });
    }

    public class Negative
    {
        [Fact]
        public void Startup_with_nothing_to_bring_over_changes_nothing() => WithFolders(_ =>
        {
            Assert.False(App.PrepareSaveFolder());
            Assert.False(File.Exists(SheetStore.FilePath));
        });

        [Fact]
        public void Startup_never_replaces_an_existing_live_sums_sheet() => WithFolders(oldDir =>
        {
            File.WriteAllText(Path.Combine(oldDir, "sheet.json"), SheetStore.Serialize(Blank(L(1, "Old", N("1")))));
            SheetStore.Save(Blank(L(1, "Current", N("2"))));
            Assert.False(App.PrepareSaveFolder());
            Assert.Equal("Current", SheetStore.Load().Sheet!.Lines[0].Label);
        });
    }
}
