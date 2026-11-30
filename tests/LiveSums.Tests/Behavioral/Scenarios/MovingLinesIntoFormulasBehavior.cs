using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As someone tidying a sheet, I drop one line onto another to fold it into that formula.</summary>
public class MovingLinesIntoFormulasBehavior
{
    public class Positive
    {
        [Fact]
        public void Given_Arc_Staff_uses_Scrolls_When_I_drop_Scrolls_onto_it_Then_the_number_moves_into_the_formula() =>
            CalculatorDriver.Run(app =>
            {
                app.DragLineOnto("Scrolls", onto: "Arc Staff");
                Assert.Equal(1, app.LineCount);
                Assert.Equal("150,000 + 420,000 = 570,000", app.Shows("Arc Staff"));
                Assert.Equal(0, app.ThreadCount);
                Assert.Equal("Moved Scrolls into Arc Staff.", app.Message);
                Assert.True(app.MessageOffersUndo);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_I_moved_a_line_in_When_I_click_Undo_in_the_message_Then_both_lines_come_back() =>
            CalculatorDriver.Run(app =>
            {
                app.DragLineOnto("Scrolls", onto: "Arc Staff").ClickUndoInMessage();
                Assert.Equal(new[] { "Arc Staff", "Scrolls" }, app.Labels);
                Assert.Equal(1, app.ThreadCount);
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_two_unlinked_lines_When_I_drop_one_onto_the_other_Then_it_is_added_on() =>
            CalculatorDriver.Run(app =>
            {
                app.DragLineOnto("Scrolls", onto: "Arc Staff");
                Assert.Equal("150,000 + 420,000 = 570,000", app.Shows("Arc Staff"));
            }, Blank(L(1, "Arc Staff", N("150000")), L(2, "Scrolls", N("420000"))));

        [Fact]
        public void Given_a_formula_line_When_I_drop_it_into_another_Then_it_goes_in_brackets() =>
            CalculatorDriver.Run(app =>
            {
                app.DragLineOnto("Parts", onto: "Total");
                Assert.Equal("2 × ( 3 + 4 ) = 14", app.Shows("Total"));
            }, Blank(L(1, "Total", N("2"), O("×"), R(2)), L(2, "Parts", N("3"), O("+"), N("4"))));
    }

    public class Negative
    {
        [Fact]
        public void Given_Arc_Staff_uses_Scrolls_When_I_drop_Arc_Staff_onto_Scrolls_Then_nothing_is_folded_in() =>
            CalculatorDriver.Run(app =>
            {
                app.DragLineOnto("Arc Staff", onto: "Scrolls");
                Assert.Equal(2, app.LineCount);
                Assert.Equal("420,000", app.ResultOf("Scrolls"));
                Assert.Equal("570,000", app.ResultOf("Arc Staff"));
            }, Blank(ArcStaffLines()));
    }
}
