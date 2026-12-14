using LiveSums.Entities.Worksheet.Api;
using LiveSums.Pages.Calculator.Model;
using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class SheetNoticeTests
{
    public class Positive
    {
        [Fact]
        public void A_damaged_sheet_says_where_its_copy_is() =>
            Assert.Contains(@"C:\x\copy.json", SheetNotice.For(new LoadResult(null, LoadProblem.Damaged, @"C:\x\copy.json")));

        [Theory]
        [InlineData(LoadProblem.DamagedNotCopied)]
        [InlineData(LoadProblem.Unreadable)]
        public void A_file_left_alone_warns_that_nothing_is_saved(LoadProblem problem) =>
            Assert.Contains("nothing you do now will be saved", SheetNotice.For(new LoadResult(null, problem)));
    }

    public class Negative
    {
        [Fact] public void No_saved_sheet_says_nothing() => Assert.Null(SheetNotice.For(new LoadResult(null)));
        [Fact] public void An_opened_sheet_says_nothing() => Assert.Null(SheetNotice.For(new LoadResult(MakeSheet())));

        [Fact]
        public void A_copied_sheet_does_not_warn_about_saving() =>
            Assert.DoesNotContain("saved.", SheetNotice.For(new LoadResult(null, LoadProblem.Damaged, "copy.json")));
    }
}
