using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class SheetMathTests
{
    public class Positive
    {
        [Fact]
        public void Links_use_other_lines_values() =>
            Assert.Equal(1800, SheetMath.Evaluator(MakeSheet(L(1, N("48")), L(2, N("37.5")), L(3, R(1), O("×"), R(2))))(3));

        [Fact]
        public void Example_sheet_values_are_right()
        {
            var get = SheetMath.Evaluator(LiveSums.Entities.Worksheet.Model.Sheet.CreateExample());
            Assert.Equal(1800, get(3));
            Assert.Equal(86400, get(4));
            Assert.Equal(19008, get(5));
            Assert.Equal(5616, get(6)!.Value, 6);
        }

        [Fact]
        public void DependsOn_follows_chains()
        {
            var sheet = MakeSheet(L(1, N("1")), L(2, R(1)), L(3, R(2)));
            Assert.True(SheetMath.DependsOn(sheet, 3, 1));
            Assert.True(SheetMath.DependsOn(sheet, 3, 3));
        }
    }

    public class Negative
    {
        [Fact] public void Missing_line_is_an_error() => Assert.True(double.IsNaN(SheetMath.Evaluator(MakeSheet(L(1, R(99))))(1)!.Value));
        [Fact] public void Link_to_empty_line_is_an_error() => Assert.True(double.IsNaN(SheetMath.Evaluator(MakeSheet(L(1), L(2, R(1), O("+"), N("1"))))(2)!.Value));
        [Fact] public void A_loop_is_an_error_not_a_hang() => Assert.True(double.IsNaN(SheetMath.Evaluator(MakeSheet(L(1, R(2)), L(2, R(1))))(1)!.Value));
        [Fact] public void Malformed_line_is_an_error() => Assert.True(double.IsNaN(SheetMath.Evaluator(MakeSheet(L(1, N("1"), Token.RP())))(1)!.Value));

        [Fact]
        public void Error_spreads_to_dependent_lines() =>
            Assert.True(double.IsInfinity(SheetMath.Evaluator(MakeSheet(L(1, N("1"), O("÷"), N("0")), L(2, R(1), O("+"), N("1"))))(2)!.Value));

        [Fact]
        public void DependsOn_is_false_for_unrelated_and_reverse()
        {
            var sheet = MakeSheet(L(1, N("1")), L(2, R(1)), L(4, N("4")));
            Assert.False(SheetMath.DependsOn(sheet, 1, 2));
            Assert.False(SheetMath.DependsOn(sheet, 4, 1));
            Assert.False(SheetMath.DependsOn(sheet, 99, 1));
        }

        [Fact]
        public void DependsOn_survives_a_loop() => Assert.False(SheetMath.DependsOn(MakeSheet(L(1, R(2)), L(2, R(1)), L(3, N("3"))), 1, 3));
    }
}
