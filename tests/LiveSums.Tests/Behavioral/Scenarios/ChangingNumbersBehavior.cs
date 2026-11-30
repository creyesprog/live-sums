using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As someone planning, I change a number and every line built on it updates.</summary>
public class ChangingNumbersBehavior
{
    public class Positive
    {
        [Fact]
        public void Given_the_salary_example_When_the_hourly_rate_changes_to_50_Then_every_line_follows() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickResultOf("Hourly rate").Type("50=");
                Assert.Equal("1,875", app.ResultOf("Weekly pay"));
                Assert.Equal("90,000", app.ResultOf("Yearly, 48 working weeks"));
                Assert.Equal("19,800", app.ResultOf("Income tax at 22%"));
                Assert.Equal("5,850", app.ResultOf("Take-home per month"));
            });

        [Fact]
        public void Given_the_salary_example_When_the_tax_rate_inside_a_formula_changes_Then_take_home_follows() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickNumber("22", @in: "Income tax at 22%").Type("20=");
                Assert.Equal("17,280", app.ResultOf("Income tax at 22%"));
                Assert.Equal("5,760", app.ResultOf("Take-home per month"));
            });

        [Fact]
        public void Given_I_changed_a_number_When_I_undo_Then_everything_goes_back_in_one_step() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickResultOf("Hourly rate").Type("500=").ClickUndo();
                Assert.Equal("5,616", app.ResultOf("Take-home per month"));
            });

        [Fact]
        public void Given_I_am_changing_a_number_When_I_type_an_operator_Then_the_line_continues() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickNumber("4", @in: "Total").Type("5+1=");
                Assert.Equal("5 × 2 + 1 = 11", app.Shows("Total"));
            }, Blank(L(1, "Total", N("4"), O("×"), N("2"))));
    }

    public class Negative
    {
        [Fact]
        public void Given_I_am_changing_a_number_When_I_type_a_second_point_Then_it_is_ignored() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickResultOf("Rate").Type("1.2.5=");
                Assert.Equal("1.25", app.ResultOf("Rate"));
            }, Blank(L(1, "Rate", N("48"))));

        [Fact]
        public void Given_I_am_changing_a_number_When_I_backspace_everything_Then_it_becomes_zero_not_empty() =>
            CalculatorDriver.Run(app =>
            {
                app.ClickResultOf("Rate").Press("back").Press("back").Press("back").Type("=");
                Assert.Equal("0", app.ResultOf("Rate"));
            }, Blank(L(1, "Rate", N("48"))));
    }
}
