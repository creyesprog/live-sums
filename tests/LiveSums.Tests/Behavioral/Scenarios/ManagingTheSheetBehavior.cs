using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As someone keeping a sheet, I label, delete and clear lines, and can always undo.</summary>
public class ManagingTheSheetBehavior
{
    public class Positive
    {
        [Fact]
        public void Given_a_line_When_I_label_it_Then_the_label_shows_on_the_paper_and_in_the_readout() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("420000").Label("Scrolls");
                Assert.Equal("Scrolls", app.ReadoutHint);
                Assert.Equal(new[] { "Scrolls" }, app.Labels);
            }, Blank());

        [Fact]
        public void Given_a_line_others_use_When_I_delete_it_Then_they_keep_its_value() =>
            CalculatorDriver.Run(app =>
            {
                app.SelectLine("Scrolls").ClickDeleteLine();
                Assert.Equal(new[] { "Arc Staff" }, app.Labels);
                Assert.Equal("150,000 + 420,000 = 570,000", app.Shows("Arc Staff"));
                Assert.True(app.MessageOffersUndo);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_I_deleted_a_line_When_I_click_Undo_in_the_message_Then_it_comes_back_linked() =>
            CalculatorDriver.Run(app =>
            {
                app.SelectLine("Scrolls").ClickDeleteLine().ClickUndoInMessage();
                Assert.Equal(2, app.LineCount);
                Assert.Equal(1, app.ThreadCount);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_a_full_sheet_When_I_click_Clear_sheet_twice_Then_it_empties_and_can_be_undone() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickClearSheet().ClickClearSheet();
                Assert.Equal(0, app.LineCount);
                Assert.Equal("Sheet cleared.", app.Message);
                app.ClickUndoInMessage();
                Assert.Equal(2, app.LineCount);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_some_typing_When_I_press_Ctrl_Z_Then_the_last_key_is_undone() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("12").PressCtrlZ();
                Assert.Equal("1", app.ShowsLine(1).Split(' ')[0]);
            }, Blank());
    }

    public class Negative
    {
        [Fact]
        public void Given_a_full_sheet_When_I_click_Clear_sheet_once_Then_it_only_asks_to_confirm() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickClearSheet();
                Assert.Equal(2, app.LineCount);
                Assert.Equal("Click again to clear", app.ClearButtonText);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_an_empty_sheet_When_I_clear_it_Then_nothing_happens_and_no_message_shows() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickClearSheet().ClickClearSheet();
                Assert.Equal("", app.Message);
                Assert.False(app.UndoAvailable);
            }, Blank());

        [Fact]
        public void Given_a_long_label_When_I_type_it_Then_it_is_cut_to_60_characters() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("1").Label(new string('x', 80));
                Assert.Equal(60, app.Labels[0].Length);
            }, Blank());

        [Fact]
        public void Given_nothing_to_undo_When_I_click_Undo_Then_nothing_changes() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickUndo();
                Assert.Equal(2, app.LineCount);
            }, Blank(ArcStaffLines()));
    }
}
