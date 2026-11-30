using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Behavioral;

/// <summary>As someone doing sums, I type calculations and see results as I go.</summary>
public class TypingCalculationsBehavior
{
    public class Positive
    {
        [Fact]
        public void Given_a_blank_sheet_When_I_type_12_plus_3_Then_I_see_15_as_I_type() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("12+3");
                Assert.Equal("15", app.Readout);
                Assert.Equal("12 + 3 = 15", app.ShowsLine(1));
            }, Blank());

        [Fact]
        public void Given_a_finished_line_When_I_type_another_Then_it_starts_a_second_line_below() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("150=").Type("420=");
                Assert.Equal(2, app.LineCount);
                Assert.True(app.IsBelow(2, upper: 1));
            }, Blank());

        [Fact]
        public void Given_a_finished_line_When_I_type_plus_4_Then_it_continues_from_that_result() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("50=").Type("+4");
                Assert.Equal("54", app.Readout);
                Assert.Equal(1, app.ThreadCount);
            }, Blank());

        [Fact]
        public void Given_a_blank_sheet_When_I_use_the_keyboard_Then_it_works_like_the_keypad() =>
            CalculatorDriver.Run(app =>
            {
                app.TypeOnKeyboard("(2+3)*4=");
                Assert.Equal("( 2 + 3 ) × 4 = 20", app.ShowsLine(1));
            }, Blank());

        [Fact]
        public void Given_a_line_When_I_press_backspace_and_change_sign_Then_the_number_updates() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("123").Press("back").Press("neg");
                Assert.Equal("−12", app.Readout);
            }, Blank());

        [Fact]
        public void Given_a_line_When_I_add_10_percent_Then_it_adds_that_share() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("200+10%");
                Assert.Equal("220", app.Readout);
            }, Blank());
    }

    public class Negative
    {
        [Fact]
        public void Given_a_blank_sheet_When_I_press_keys_that_cannot_start_a_line_Then_nothing_appears() =>
            CalculatorDriver.Run(app =>
            {
                app.Press(")").Press("%").Press("back").Type("=");
                Assert.Equal(0, app.LineCount);
                Assert.False(app.UndoAvailable);
            }, Blank());

        [Fact]
        public void Given_a_blank_sheet_When_I_divide_by_zero_Then_the_result_says_Error() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("1/0=");
                Assert.Equal("Error", app.ResultOfLine(1));
            }, Blank());

        [Fact]
        public void Given_a_blank_sheet_When_I_type_letters_Then_they_are_ignored() =>
            CalculatorDriver.Run(app =>
            {
                app.TypeOnKeyboard("abc");
                Assert.Equal(0, app.LineCount);
            }, Blank());

        [Fact]
        public void Given_a_number_When_I_type_a_second_point_Then_it_is_ignored() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("1.2.5");
                Assert.Equal("1.25", app.Readout);
            }, Blank());

        [Fact]
        public void Given_a_line_When_I_clear_it_and_finish_Then_the_empty_line_disappears() =>
            CalculatorDriver.Run(app =>
            {
                app.Type("5").Press("clear").Type("=");
                Assert.Equal(0, app.LineCount);
            }, Blank());
    }
}
