using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Integration;

public class SheetStoreTests
{
    /// <summary>Runs with fresh, empty "new" (Live Sums) and "old" (Threadline) folders, then restores the test folders.</summary>
    static void WithFolders(Action<string, string> test)
    {
        var (keepNew, keepOld) = (SheetStore.DataDir, SheetStore.LegacyDataDir);
        var root = Path.Combine(TestFolders.DataDir, "migrate-" + Guid.NewGuid().ToString("N"));
        string newDir = Path.Combine(root, "LiveSums"), oldDir = Path.Combine(root, "Threadline");
        Directory.CreateDirectory(oldDir);
        try { SheetStore.DataDir = newDir; SheetStore.LegacyDataDir = oldDir; test(newDir, oldDir); }
        finally { SheetStore.DataDir = keepNew; SheetStore.LegacyDataDir = keepOld; }
    }

    static void SaveOld(string oldDir, Sheet sheet) => File.WriteAllText(Path.Combine(oldDir, "sheet.json"), SheetStore.Serialize(sheet));

    public class Positive
    {
        [Fact]
        public void Sheet_saved_under_the_old_name_is_copied_over() => WithFolders((newDir, oldDir) =>
        {
            SaveOld(oldDir, MakeSheet(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000"))));
            Assert.True(SheetStore.MigrateLegacy());
            var loaded = SheetStore.Load().Sheet!;
            Assert.Equal("Arc Staff", loaded.Lines[0].Label);
            Assert.Equal("150000 + [2]", loaded.Lines[0].Text());
        });

        [Fact]
        public void The_old_file_is_kept() => WithFolders((newDir, oldDir) =>
        {
            SaveOld(oldDir, MakeSheet(L(1, N("5"))));
            SheetStore.MigrateLegacy();
            Assert.True(File.Exists(Path.Combine(oldDir, "sheet.json")));
        });

        [Fact]
        public void Save_then_load_round_trips()
        {
            var sheet = MakeSheet(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000")));
            sheet.Lines[1].Tokens[0].Note = "note";
            SheetStore.Save(sheet);

            var back = SheetStore.Load().Sheet!;
            Assert.Equal("Arc Staff", back.Lines[0].Label);
            Assert.Equal("150000 + [2]", back.Lines[0].Text());
            Assert.Equal("note", back.Lines[1].Tokens[0].Note);
            Assert.Equal(sheet.NextId, back.NextId);
        }

        [Fact]
        public void Tests_use_a_temp_folder_not_your_sheet()
        {
            Assert.StartsWith(Path.GetTempPath(), SheetStore.DataDir);
            Assert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SheetStore.FilePath);
        }

        [Theory]
        [InlineData("{ not json")]
        [InlineData("")]
        [InlineData("{\"Lines\":null}")]
        [InlineData("{\"Lines\":[null]}")]
        [InlineData("{\"Lines\":[{\"Id\":1,\"Tokens\":null}]}")]
        [InlineData("{\"Lines\":[{\"Id\":1,\"Tokens\":[null]}]}")]
        [InlineData("{\"Lines\":[{\"Id\":1,\"Tokens\":[{\"Kind\":0,\"V\":null}]}]}")]
        public void A_damaged_sheet_is_copied_exactly(string damaged) => WithFolders((newDir, _) =>
        {
            Directory.CreateDirectory(newDir);
            File.WriteAllText(SheetStore.FilePath, damaged);
            var result = SheetStore.Load();
            Assert.Equal(LoadProblem.Damaged, result.Problem);
            Assert.True(result.CanSave);
            Assert.Equal(damaged, File.ReadAllText(result.CopyPath!));
        });

        [Fact]
        public void Each_damaged_sheet_gets_its_own_copy() => WithFolders((newDir, _) =>
        {
            Directory.CreateDirectory(newDir);
            foreach (var text in new[] { "{ one", "{ two", "{ three" })
            {
                File.WriteAllText(SheetStore.FilePath, text);
                SheetStore.Load();
            }
            var copies = Directory.GetFiles(newDir, "sheet.damaged-*.json").Select(File.ReadAllText);
            Assert.Equal(new[] { "{ one", "{ three", "{ two" }, copies.Order(StringComparer.Ordinal));
        });

        [Fact]
        public void A_sheet_in_use_for_a_moment_still_opens() => WithFolders((_, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, "Mine", N("5"))));
            var inUse = new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
            var keep = SheetStore.WaitToRetry;
            try
            {
                SheetStore.WaitToRetry = _ => inUse.Dispose();
                var result = SheetStore.Load();
                Assert.Equal(LoadProblem.None, result.Problem);
                Assert.Equal("Mine", result.Sheet!.Lines[0].Label);
            }
            finally { SheetStore.WaitToRetry = keep; inUse.Dispose(); }
        });

        [Fact]
        public void Saving_replaces_the_file_instead_of_writing_into_it() => WithFolders((_, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, "Before", N("1"))));
            // A reader that already has the old file open keeps seeing all of it.
            using var old = new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            SheetStore.Save(MakeSheet(L(1, "After", N("2"))));
            Assert.Contains("Before", new StreamReader(old).ReadToEnd());
            Assert.Equal("After", SheetStore.Load().Sheet!.Lines[0].Label);
        });

        [Fact]
        public void A_sheet_in_use_for_a_moment_is_still_saved() => WithFolders((_, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, "Before", N("1"))));
            var inUse = new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
            var keep = SheetStore.WaitToRetry;
            try
            {
                SheetStore.WaitToRetry = _ => inUse.Dispose();
                SheetStore.Save(MakeSheet(L(1, "After", N("2"))));
            }
            finally { SheetStore.WaitToRetry = keep; inUse.Dispose(); }
            Assert.Equal("After", SheetStore.Load().Sheet!.Lines[0].Label);
        });

        [Fact]
        public void Saving_leaves_only_the_sheet_behind() => WithFolders((newDir, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, N("1"))));
            Assert.Equal(new[] { SheetStore.FilePath }, Directory.GetFiles(newDir));
        });
    }

    public class Negative
    {
        [Fact]
        public void An_existing_live_sums_sheet_is_never_overwritten() => WithFolders((newDir, oldDir) =>
        {
            SaveOld(oldDir, MakeSheet(L(1, "Old", N("1"))));
            SheetStore.Save(MakeSheet(L(1, "Current", N("2"))));
            Assert.False(SheetStore.MigrateLegacy());
            Assert.Equal("Current", SheetStore.Load().Sheet!.Lines[0].Label);
        });

        [Fact]
        public void Nothing_to_copy_when_there_is_no_old_sheet() => WithFolders((newDir, oldDir) =>
        {
            Assert.False(SheetStore.MigrateLegacy());
            Assert.False(File.Exists(SheetStore.FilePath));
        });

        [Fact]
        public void Nothing_to_copy_when_the_old_folder_is_turned_off() => WithFolders((newDir, oldDir) =>
        {
            SaveOld(oldDir, MakeSheet(L(1, N("1"))));
            SheetStore.LegacyDataDir = null;
            Assert.False(SheetStore.MigrateLegacy());
        });

        [Fact]
        public void A_copy_that_fails_does_not_throw() => WithFolders((newDir, oldDir) =>
        {
            SaveOld(oldDir, MakeSheet(L(1, N("1"))));
            Directory.CreateDirectory(Path.GetDirectoryName(newDir)!);
            File.WriteAllText(newDir, "x");   // a file where the new folder should be
            Assert.False(SheetStore.MigrateLegacy());
        });

        [Fact]
        public void Tests_never_read_the_real_old_sheet() => Assert.Null(SheetStore.LegacyDataDir);

        [Fact]
        public void Missing_file_loads_nothing()
        {
            File.Delete(SheetStore.FilePath);
            Assert.Null(SheetStore.Load().Sheet);
        }

        [Fact]
        public void Corrupt_file_loads_nothing_instead_of_crashing()
        {
            Directory.CreateDirectory(SheetStore.DataDir);
            File.WriteAllText(SheetStore.FilePath, "{ not json");
            Assert.Null(SheetStore.Load().Sheet);
        }

        [Fact] public void Internal_flags_are_not_saved() => Assert.DoesNotContain("IsValueEnd", SheetStore.Serialize(MakeSheet(L(1, N("1")))));
        [Fact] public void Null_json_gives_an_empty_sheet() => Assert.Empty(SheetStore.Deserialize("null").Lines);

        [Fact]
        public void Saving_to_an_unwritable_place_does_not_throw()
        {
            var keep = SheetStore.DataDir;
            try
            {
                SheetStore.DataDir = Path.Combine(TestFolders.DataDir, "file-not-folder");
                Directory.CreateDirectory(TestFolders.DataDir);
                File.WriteAllText(SheetStore.DataDir, "x");   // a file where the folder should be
                SheetStore.Save(MakeSheet(L(1, N("1"))));
            }
            finally { SheetStore.DataDir = keep; }
        }

        [Fact]
        public void A_sheet_that_stays_in_use_must_not_be_saved_over() => WithFolders((newDir, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, N("5"))));
            using var inUse = new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
            var result = SheetStore.Load();
            Assert.Equal(LoadProblem.Unreadable, result.Problem);
            Assert.False(result.CanSave);
            Assert.Empty(Directory.GetFiles(newDir, "sheet.damaged-*"));
        });

        [Fact]
        public void A_damaged_sheet_with_no_copy_must_not_be_saved_over() =>
            Assert.False(new LoadResult(null, LoadProblem.DamagedNotCopied).CanSave);

        [Fact]
        public void A_good_or_missing_sheet_makes_no_copy() => WithFolders((newDir, _) =>
        {
            Assert.Equal(new LoadResult(null), SheetStore.Load());
            SheetStore.Save(MakeSheet(L(1, N("5"))));
            Assert.Equal(LoadProblem.None, SheetStore.Load().Problem);
            Assert.Empty(Directory.GetFiles(newDir, "sheet.damaged-*"));
        });

        [Fact]
        public void A_save_that_cannot_finish_leaves_the_old_sheet_whole() => WithFolders((_, _) =>
        {
            SheetStore.Save(MakeSheet(L(1, "Before", N("1"))));
            using (new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
                SheetStore.Save(MakeSheet(L(1, "After", N("2"))));
            Assert.Equal("Before", SheetStore.Load().Sheet!.Lines[0].Label);
        });
    }
}
