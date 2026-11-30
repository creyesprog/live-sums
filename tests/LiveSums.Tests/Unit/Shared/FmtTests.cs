using System.Windows;
using System.Windows.Media;
using LiveSums.Shared.Config;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;
using Xunit;

namespace LiveSums.Tests.Unit;

public class FmtTests
{
    public class Positive
    {
        [Theory]
        [InlineData("0", "0")]
        [InlineData("48", "48")]
        [InlineData("1234", "1,234")]
        [InlineData("150000", "150,000")]
        [InlineData("1234567.5", "1,234,567.5")]
        [InlineData("12.", "12.")]          // keeps a trailing point while typing
        [InlineData("0.50", "0.50")]        // keeps trailing zeros while typing
        [InlineData("-1500", "−1,500")]
        [InlineData(".5", "0.5")]
        public void Typed_keeps_what_you_typed_and_adds_separators(string raw, string shown) => Assert.Equal(shown, Fmt.Typed(raw));

        [Theory]
        [InlineData(0, "0")]
        [InlineData(570000, "570,000")]
        [InlineData(-42.5, "−42.5")]
        [InlineData(0.1 + 0.2, "0.3")]           // floating-point noise is rounded away
        [InlineData(1.0 / 3, "0.3333333333")]    // at most 10 decimal places
        [InlineData(1e20, "1E+20")]
        [InlineData(2.5e-12, "2.5E−12")]
        public void Value_formats_results(double v, string shown) => Assert.Equal(shown, Fmt.Value(v));

        [Fact] public void Plain_is_for_copying() => Assert.Equal("570000", Fmt.Plain(570000));
        [Fact] public void Plain_rounds_noise() => Assert.Equal("0.3", Fmt.Plain(0.1 + 0.2));
    }

    public class Negative
    {
        [Fact] public void Value_of_nothing_is_empty() => Assert.Equal("", Fmt.Value(null));
        [Fact] public void NaN_shows_error() => Assert.Equal("Error", Fmt.Value(double.NaN));
        [Fact] public void Infinity_shows_error() => Assert.Equal("Error", Fmt.Value(double.PositiveInfinity));
        [Fact] public void Minus_zero_while_typing() => Assert.Equal("−0", Fmt.Typed("-0"));
        [Fact] public void Non_digit_text_is_left_alone() => Assert.Equal("1e5000", Fmt.Typed("1e5000"));

        [Fact]
        public void IsError_only_for_nan_and_infinity()
        {
            Assert.True(Fmt.IsError(double.NaN));
            Assert.True(Fmt.IsError(double.NegativeInfinity));
            Assert.False(Fmt.IsError(1));
            Assert.False(Fmt.IsError(null));
        }
    }
}
