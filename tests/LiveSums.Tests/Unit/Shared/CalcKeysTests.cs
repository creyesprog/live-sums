using System.Windows;
using System.Windows.Media;
using LiveSums.Shared.Config;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;
using Xunit;

namespace LiveSums.Tests.Unit;

public class CalcKeysTests
{
    public class Positive
    {
        [Theory]
        [InlineData("0")] [InlineData("9")] [InlineData(".")]
        public void Digits(string k) => Assert.True(CalcKeys.IsDigit(k));

        [Theory]
        [InlineData("+")] [InlineData("−")] [InlineData("×")] [InlineData("÷")] [InlineData("^")]
        public void Operators(string k) => Assert.True(CalcKeys.IsOperator(k));
    }

    public class Negative
    {
        [Theory]
        [InlineData("")] [InlineData("10")] [InlineData("a")] [InlineData("eq")] [InlineData("+")]
        public void Not_digits(string k) => Assert.False(CalcKeys.IsDigit(k));

        [Theory]
        [InlineData("-")] [InlineData("*")] [InlineData("/")] [InlineData("%")] [InlineData("1")]
        public void Ascii_lookalikes_are_not_operators(string k) => Assert.False(CalcKeys.IsOperator(k));
    }
}
