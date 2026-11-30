using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class WorksheetModelTests
{
    public class Positive
    {
        [Fact]
        public void AppendDigit_builds_numbers()
        {
            var t = Token.Num("0");
            foreach (var k in new[] { "1", "2", ".", "5" }) t.AppendDigit(k);
            Assert.Equal("12.5", t.V);
        }

        [Fact] public void AppendDigit_after_minus_zero() { var t = Token.Num("-0"); t.AppendDigit("7"); Assert.Equal("-7", t.V); }
        [Fact] public void EnsureOperand_adds_times_after_a_value() { var l = L(1, N("2")); l.EnsureOperand(); Assert.Equal("2 ×", l.Text()); }
        [Fact] public void IsSingleNumber() => Assert.True(L(1, N("5")).IsSingleNumber);
        [Fact] public void OpenBrackets_counts() => Assert.Equal(1, L(1, Token.LP(), Token.LP(), N("1"), Token.RP()).OpenBrackets);

        [Fact]
        public void Removing_a_line_keeps_its_value_where_it_was_used()
        {
            var sheet = MakeSheet(L(1, N("6"), O("×"), N("7")), L(2, R(1), O("+"), N("1")));
            sheet.RemoveLineKeepingValue(1);
            Assert.Equal("42 + 1", sheet.Find(2)!.Text());
        }

        [Fact]
        public void Clone_is_independent()
        {
            var a = Token.Num("5"); a.Note = "x";
            var b = a.Clone(); b.V = "6";
            Assert.Equal("5", a.V);
            Assert.Equal("x", b.Note);
        }

        [Fact]
        public void Example_sheet()
        {
            var ex = LiveSums.Entities.Worksheet.Model.Sheet.CreateExample();
            Assert.True(ex.Example);
            Assert.Equal(6, ex.Lines.Count);
            Assert.Equal(7, ex.NextId);
        }
    }

    public class Negative
    {
        [Fact] public void Second_point_is_ignored() { var t = Token.Num("1.2"); t.AppendDigit("."); Assert.Equal("1.2", t.V); }
        [Fact] public void Digits_stop_at_15() { var t = Token.Num(new string('9', 15)); t.AppendDigit("1"); Assert.Equal(new string('9', 15), t.V); }
        [Fact] public void EnsureOperand_does_nothing_after_an_operator() { var l = L(1, N("2"), O("+")); l.EnsureOperand(); Assert.Equal("2 +", l.Text()); }
        [Fact] public void EnsureOperand_does_nothing_on_empty_line() { var l = L(1); l.EnsureOperand(); Assert.Empty(l.Tokens); }
        [Fact] public void Formula_is_not_a_single_number() => Assert.False(L(1, N("5"), O("+"), N("1")).IsSingleNumber);
        [Fact] public void Link_is_not_a_single_number() => Assert.False(L(1, R(2)).IsSingleNumber);
        [Fact] public void Find_missing_line_is_null() => Assert.Null(MakeSheet(L(1, N("1"))).Find(2));

        [Fact]
        public void Removing_a_broken_line_leaves_zero()
        {
            var sheet = MakeSheet(L(1, N("1"), O("÷"), N("0")), L(2, R(1), O("+"), N("1")));
            sheet.RemoveLineKeepingValue(1);
            Assert.Equal("0 + 1", sheet.Find(2)!.Text());
        }

        [Fact]
        public void Removing_a_missing_line_changes_nothing()
        {
            var sheet = MakeSheet(L(1, N("1")));
            sheet.RemoveLineKeepingValue(9);
            Assert.Single(sheet.Lines);
        }
    }
}
