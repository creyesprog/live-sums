using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class ExpressionTests
{
    static double? Eval(params Token[] t) => Expression.Eval(t, _ => null);

    public class Positive
    {
        [Fact] public void Single_number() => Assert.Equal(37.5, Eval(N("37.5")));
        [Fact] public void Addition() => Assert.Equal(15, Eval(N("7"), O("+"), N("8")));
        [Fact] public void Subtraction() => Assert.Equal(-1, Eval(N("7"), O("−"), N("8")));
        [Fact] public void Multiplication_before_addition() => Assert.Equal(14, Eval(N("2"), O("+"), N("3"), O("×"), N("4")));
        [Fact] public void Division() => Assert.Equal(2.5, Eval(N("10"), O("÷"), N("4")));
        [Fact] public void Left_to_right_division() => Assert.Equal(1, Eval(N("8"), O("÷"), N("4"), O("÷"), N("2")));
        [Fact] public void Power() => Assert.Equal(1024, Eval(N("2"), O("^"), N("10")));
        [Fact] public void Power_is_right_associative() => Assert.Equal(512, Eval(N("2"), O("^"), N("3"), O("^"), N("2")));
        [Fact] public void Unary_minus_binds_looser_than_power() => Assert.Equal(-4, Eval(O("−"), N("2"), O("^"), N("2")));
        [Fact] public void Negative_number_literal() => Assert.Equal(-3, Eval(N("-5"), O("+"), N("2")));
        [Fact] public void Times_negative() => Assert.Equal(-10, Eval(N("5"), O("×"), O("−"), N("2")));
        [Fact] public void Brackets() => Assert.Equal(20, Eval(Token.LP(), N("2"), O("+"), N("3"), Token.RP(), O("×"), N("4")));
        [Fact] public void Unclosed_bracket_is_closed_automatically() => Assert.Equal(5, Eval(Token.LP(), N("2"), O("+"), N("3")));
        [Fact] public void Trailing_operator_is_ignored_while_typing() => Assert.Equal(7, Eval(N("7"), O("+")));
        [Fact] public void Percent_on_its_own_divides_by_100() => Assert.Equal(0.22, Eval(N("22"), Token.Pct()));
        [Fact] public void Percent_of_a_product() => Assert.Equal(19008, Eval(N("86400"), O("×"), N("22"), Token.Pct()));
        [Fact] public void Adding_a_percent_adds_that_share() => Assert.Equal(220, Eval(N("200"), O("+"), N("10"), Token.Pct())!.Value, 9);
        [Fact] public void Subtracting_a_percent_removes_that_share() => Assert.Equal(180, Eval(N("200"), O("−"), N("10"), Token.Pct())!.Value, 9);
        [Fact] public void Links_use_the_given_values() => Assert.Equal(10, Expression.Eval(new[] { R(1), O("×"), N("2") }, _ => 5));
    }

    public class Negative
    {
        [Fact] public void Empty_line_has_no_value() => Assert.Null(Eval());
        [Fact] public void Only_operators_has_no_value() => Assert.Null(Eval(O("+"), O("×")));
        [Fact] public void Trailing_open_bracket_is_ignored() => Assert.Equal(7, Eval(N("7"), O("×"), Token.LP()));
        [Fact] public void Divide_by_zero_is_infinite() => Assert.True(double.IsInfinity(Eval(N("1"), O("÷"), N("0"))!.Value));
        [Fact] public void Unparseable_number_counts_as_zero() => Assert.Equal(5, Eval(N("-"), O("+"), N("5")));
        [Fact] public void Link_without_a_value_is_nan() => Assert.True(double.IsNaN(Expression.Eval(new[] { R(1) }, _ => null)!.Value));
        [Fact] public void Stray_close_bracket_throws() => Assert.Throws<FormatException>(() => Eval(N("1"), Token.RP()));
        [Fact] public void Two_numbers_in_a_row_throws() => Assert.Throws<FormatException>(() => Eval(N("1"), N("2")));
        [Fact] public void Leading_percent_throws() => Assert.Throws<FormatException>(() => Eval(Token.Pct(), N("2")));
    }
}
