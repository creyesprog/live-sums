using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As someone building on earlier sums, I click a result to use it in another line, and it stays linked.</summary>
public class LinkingResultsBehavior
{
    public class Positive
    {
        [Fact]
        public void Given_a_result_When_I_click_it_while_typing_Then_it_is_used_and_a_thread_is_drawn() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("2*").ClickResultOf("Rate");
                Assert.Equal("96", app.Readout);
                Assert.Equal(1, app.ThreadCount);
            }, Blank(L(1, "Rate", N("48"))));

        [Fact]
        public void Given_a_linked_result_When_its_source_changes_Then_the_linked_line_follows() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("2*").ClickResultOf("Rate").Type("=").ClickResultOf("Rate").Type("50=");
                Assert.Equal("100", app.ResultOfLine(2));
            }, Blank(L(1, "Rate", N("48"))));

        [Fact]
        public void Given_nothing_selected_When_I_click_a_result_Then_a_new_line_starts_from_it() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickResultOf("Arc Staff");
                Assert.Equal(3, app.LineCount);
                Assert.Equal("570,000", app.Readout);
            }, Blank(ArcStaffLines()));
    }

    public class Negative
    {
        [Fact]
        public void Given_a_line_built_on_mine_When_I_click_its_result_Then_it_is_refused_with_a_reason() =>
            CalculatorDriver.Run(app =>
            {
                app.SelectLine("Scrolls").ClickResultOf("Arc Staff");
                Assert.Contains("can't loop back", app.Message);
                Assert.Equal("420,000", app.ResultOf("Scrolls"));
            }, Blank(ArcStaffLines()));

        [Fact]
        public void Given_I_am_typing_a_line_When_I_click_its_own_result_Then_nothing_changes() =>
            CalculatorDriver.Run(app =>
            {
                app.SelectLine("Sum").ClickResultOf("Sum");
                Assert.Equal("1 + 2 = 3", app.Shows("Sum"));
            }, Blank(L(1, "Sum", N("1"), O("+"), N("2"))));
    }
}
