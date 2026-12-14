using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Tests.Support;
using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As a new or returning user, the app opens with something useful and never loses my sheet.</summary>
public class FirstLaunchBehavior
{
    /// <summary>Gives the scenario empty Live Sums and Threadline save folders, then restores the test folders.</summary>
    static void WithFreshFolders(Action<string> scenario)
    {
        var root = Path.Combine(TestFolders.DataDir, "launch-" + Guid.NewGuid().ToString("N"));
        string oldDir = Path.Combine(root, "Threadline");
        Directory.CreateDirectory(oldDir);
        SheetStore.DataDir = Path.Combine(root, "LiveSums");
        SheetStore.LegacyDataDir = oldDir;
        try { scenario(oldDir); }
        finally { TestFolders.Redirect(); }
    }

    public class Positive
    {
        [Fact]
        public void Given_no_saved_sheet_When_I_open_the_app_Then_I_see_the_salary_example_with_a_notice() =>
            CalculatorDriver.Run(app =>
            {
                Assert.True(app.ExampleNoticeShown);
                Assert.Equal("5,616", app.ResultOf("Take-home per month"));
            });

        [Fact]
        public void Given_the_example_When_I_click_Keep_it_Then_the_notice_goes_and_the_lines_stay() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickKeepIt();
                Assert.False(app.ExampleNoticeShown);
                Assert.Equal(6, app.LineCount);
            });

        [Fact]
        public void Given_the_example_When_I_click_Start_blank_Then_I_get_an_empty_sheet() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickStartBlank();
                Assert.Equal(0, app.LineCount);
                Assert.False(app.ExampleNoticeShown);
            });

        [Fact]
        public void Given_a_sheet_saved_by_Threadline_When_I_open_Live_Sums_Then_my_lines_are_there() =>
            WithFreshFolders(oldDir =>
            {
                File.WriteAllText(Path.Combine(oldDir, "sheet.json"), SheetStore.Serialize(Blank(ArcStaffLines())));
                CalculatorDriver.Launch(app =>
                {
                    Assert.Equal(new[] { "Arc Staff", "Scrolls" }, app.Labels);
                    Assert.Equal("570,000", app.ResultOf("Arc Staff"));
                });
            });

        [Fact]
        public void Given_I_worked_on_a_sheet_When_I_open_the_app_again_Then_it_is_as_I_left_it() =>
            WithFreshFolders(_ =>
            {
                CalculatorDriver.Launch(app => app.ClickStartBlank().Type("42=").Type("8="));
                CalculatorDriver.Launch(app =>
                {
                    Assert.Equal(2, app.LineCount);
                    Assert.Equal("42", app.ResultOfLine(1));
                });
            });

        [Fact]
        public void Given_a_damaged_save_file_When_I_open_the_app_Then_it_keeps_a_copy_and_tells_me_where() =>
            WithFreshFolders(_ =>
            {
                Directory.CreateDirectory(SheetStore.DataDir);
                File.WriteAllText(SheetStore.FilePath, "{ damaged");
                CalculatorDriver.Launch(app =>
                {
                    var copy = Directory.GetFiles(SheetStore.DataDir, "sheet.damaged-*.json").Single();
                    Assert.Equal("{ damaged", File.ReadAllText(copy));
                    Assert.Contains(copy, app.SheetNotice);
                    app.DismissNotice();
                    Assert.Equal("", app.SheetNotice);
                    app.ClickStartBlank().Type("42=");
                });
                CalculatorDriver.Launch(app =>
                {
                    Assert.Equal("42", app.ResultOfLine(1));
                    Assert.Equal("", app.SheetNotice);
                });
            });
    }

    public class Negative
    {
        [Fact]
        public void Given_a_saved_sheet_that_is_not_the_example_When_I_open_the_app_Then_no_example_notice_shows() =>
            CalculatorDriver.Run(app => Assert.False(app.ExampleNoticeShown), Blank(ArcStaffLines()));

        [Fact]
        public void Given_both_an_old_Threadline_sheet_and_a_Live_Sums_sheet_When_I_open_the_app_Then_the_Live_Sums_sheet_wins() =>
            WithFreshFolders(oldDir =>
            {
                File.WriteAllText(Path.Combine(oldDir, "sheet.json"), SheetStore.Serialize(Blank(L(1, "Old", N("1")))));
                SheetStore.Save(Blank(L(1, "Current", N("2"))));
                CalculatorDriver.Launch(app => Assert.Equal(new[] { "Current" }, app.Labels));
            });

        [Fact]
        public void Given_a_damaged_save_file_When_I_open_the_app_Then_it_opens_the_example_instead_of_crashing() =>
            WithFreshFolders(_ =>
            {
                Directory.CreateDirectory(SheetStore.DataDir);
                File.WriteAllText(SheetStore.FilePath, "{ damaged");
                CalculatorDriver.Launch(app => Assert.True(app.ExampleNoticeShown));
            });

        [Fact]
        public void Given_a_sheet_another_program_is_using_When_I_open_the_app_and_type_Then_my_sheet_is_left_alone() =>
            WithFreshFolders(_ =>
            {
                SheetStore.Save(Blank(L(1, "Mine", N("5"))));
                var inUse = new FileStream(SheetStore.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
                try
                {
                    // Free again right after the app gave up on it, as when a backup finishes.
                    CalculatorDriver.Launch(app =>
                    {
                        inUse.Dispose();
                        app.Type("42=");
                        Assert.Contains("nothing you do now will be saved", app.SheetNotice);
                        Assert.False(app.NoticeCanBeDismissed);
                    });
                }
                finally { inUse.Dispose(); }
                CalculatorDriver.Launch(app => Assert.Equal(new[] { "Mine" }, app.Labels));
            });

        [Fact]
        public void Given_a_good_sheet_When_I_open_the_app_Then_no_warning_shows() =>
            CalculatorDriver.Run(app => Assert.Equal("", app.SheetNotice), Blank(ArcStaffLines()));
    }
}
