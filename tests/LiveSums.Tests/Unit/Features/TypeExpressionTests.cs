using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.TypeExpression.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class TypeExpressionTests
{
    static string Typed(params string[] keys)
    {
        var line = new Line();
        foreach (var k in keys) TypeExpression.ApplyKey(line, k);
        return line.Text();
    }

    static SheetSession Press(SheetSession s, params string[] keys) { foreach (var k in keys) TypeExpression.Press(s, k); return s; }

    public class Positive
    {
        [Fact] public void Digits_build_one_number() => Assert.Equal("150000", Typed("1", "5", "0", "0", "0", "0"));
        [Fact] public void Decimal_point() => Assert.Equal("37.5", Typed("3", "7", ".", "5"));
        [Fact] public void Point_first_becomes_zero_point() => Assert.Equal("0.5", Typed(".", "5"));
        [Fact] public void Operator_between_numbers() => Assert.Equal("7 + 8", Typed("7", "+", "8"));
        [Fact] public void All_operators() => Assert.Equal("1 + 2 − 3 × 4 ÷ 5 ^ 6", Typed("1", "+", "2", "−", "3", "×", "4", "÷", "5", "^", "6"));
        [Fact] public void New_operator_replaces_the_last_one() => Assert.Equal("7 ×", Typed("7", "+", "×"));
        [Fact] public void Minus_after_times_makes_a_negative() => Assert.Equal("5 × − 2", Typed("5", "×", "−", "2"));
        [Fact] public void Operator_after_negative_sign_replaces_both() => Assert.Equal("5 +", Typed("5", "×", "−", "+"));
        [Fact] public void Line_can_start_with_minus() => Assert.Equal("− 4", Typed("−", "4"));
        [Fact] public void Brackets() => Assert.Equal("( 2 + 3 ) × 4", Typed("(", "2", "+", "3", ")", "×", "4"));
        [Fact] public void Bracket_after_number_multiplies() => Assert.Equal("2 × ( 3", Typed("2", "(", "3"));
        [Fact] public void Number_after_close_bracket_multiplies() => Assert.Equal("( 3 ) × 2", Typed("(", "3", ")", "2"));
        [Fact] public void Percent() => Assert.Equal("22 %", Typed("2", "2", "%"));
        [Fact] public void Number_after_percent_multiplies() => Assert.Equal("10 % × 5", Typed("1", "0", "%", "5"));
        [Fact] public void Sign_flips_the_last_number() => Assert.Equal("-12", Typed("1", "2", "neg"));
        [Fact] public void Sign_flips_back() => Assert.Equal("12", Typed("1", "2", "neg", "neg"));
        [Fact] public void Sign_on_empty_line_starts_negative() => Assert.Equal("-5", Typed("neg", "5"));
        [Fact] public void Sign_after_bracket_multiplies_by_minus_one() => Assert.Equal("( 2 ) × -1", Typed("(", "2", ")", "neg"));
        [Fact] public void Backspace_removes_a_digit() => Assert.Equal("12", Typed("1", "2", "3", "back"));
        [Fact] public void Backspace_removes_an_operator() => Assert.Equal("12", Typed("1", "2", "+", "back"));
        [Fact] public void Backspace_removes_a_one_digit_number() => Assert.Equal("1 +", Typed("1", "+", "2", "back"));
        [Fact] public void Clear_empties_the_line() => Assert.Equal("", Typed("1", "+", "2", "clear"));

        [Fact]
        public void Typing_on_an_empty_sheet_starts_a_line()
        {
            var s = Press(Session(), "7", "+", "8");
            Assert.Single(s.Sheet.Lines);
            Assert.Equal(15, s.Value(s.Current!.Value));
        }

        [Fact]
        public void Equals_finishes_the_line()
        {
            var s = Press(Session(), "7", "eq");
            Assert.Null(s.Current);
            Assert.Equal(s.Sheet.Lines[0].Id, s.Last);
        }

        [Fact]
        public void Typing_after_equals_starts_a_second_line_below()
        {
            var s = Press(Session(), "1", "5", "0", "eq", "4", "2", "0", "eq");
            Assert.Equal(2, s.Sheet.Lines.Count);
            Assert.Equal("420", s.Sheet.Lines[1].Text());
            Assert.True(s.Sheet.Lines[1].Y > s.Sheet.Lines[0].Y);
        }

        [Fact]
        public void Operator_after_finishing_continues_from_that_result()
        {
            var s = Press(Session(), "5", "0", "eq", "+", "4");
            Assert.Equal($"[{s.Sheet.Lines[0].Id}] + 4", s.CurrentLine!.Text());
            Assert.Equal(54, s.Value(s.Current!.Value));
        }

        [Fact]
        public void Each_key_is_one_undo_step()
        {
            var s = Press(Session(), "1", "2");
            Assert.Equal(2, s.UndoDepth);
        }
    }

    public class Negative
    {
        [Fact] public void Second_point_is_ignored() => Assert.Equal("1.25", Typed("1", ".", "2", ".", "5"));
        [Fact] public void Numbers_stop_at_15_digits() => Assert.Equal(new string('9', 15), Typed(Enumerable.Repeat("9", 20).ToArray()));
        [Fact] public void Line_cannot_start_with_times() => Assert.Equal("", Typed("×"));
        [Fact] public void Only_minus_after_open_bracket() => Assert.Equal("( −", Typed("(", "×", "−"));
        [Fact] public void Close_bracket_needs_an_open_one() => Assert.Equal("3", Typed("3", ")"));
        [Fact] public void Close_bracket_needs_a_value_first() => Assert.Equal("( 3 +", Typed("(", "3", "+", ")"));
        [Fact] public void Percent_once_only() => Assert.Equal("22 %", Typed("2", "2", "%", "%"));
        [Fact] public void Percent_needs_a_value() => Assert.Equal("", Typed("%"));
        [Fact] public void Backspace_on_negative_digit_keeps_minus_zero() => Assert.Equal("-0", Typed("neg", "5", "back"));
        [Fact] public void Backspace_on_empty_line_does_nothing() => Assert.Equal("", Typed("back"));
        [Fact] public void Unknown_key_changes_nothing() => Assert.Equal("1", Typed("1", "nonsense"));

        [Theory]
        [InlineData("back")] [InlineData("clear")] [InlineData(")")] [InlineData("%")] [InlineData("eq")]
        public void Keys_that_cannot_start_a_line_do_nothing(string key)
        {
            var s = Press(Session(), key);
            Assert.Empty(s.Sheet.Lines);
            Assert.False(s.CanUndo);
        }

        [Fact]
        public void Operator_with_nothing_finished_starts_a_plain_line()
        {
            var s = Press(Session(), "−", "3");
            Assert.Equal("− 3", s.CurrentLine!.Text());
        }

        [Fact]
        public void Finishing_an_empty_line_removes_it() => Assert.Empty(Press(Session(), "5", "clear", "eq").Sheet.Lines);
    }
}
