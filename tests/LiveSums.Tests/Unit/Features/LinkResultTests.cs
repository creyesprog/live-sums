using LiveSums.Features.LinkResult.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class LinkResultTests
{
    public class Positive
    {
        [Fact]
        public void With_nothing_selected_starts_a_line_from_it()
        {
            var s = Session(L(1, N("48")));
            Assert.Null(LinkResult.Tap(s, 1));
            Assert.Equal(2, s.Sheet.Lines.Count);
            Assert.Equal("[1]", s.CurrentLine!.Text());
        }

        [Fact]
        public void While_typing_adds_it()
        {
            var s = Session(L(1, N("48")));
            TypeExpression.Press(s, "2"); TypeExpression.Press(s, "×");
            LinkResult.Tap(s, 1);
            Assert.Equal("2 × [1]", s.CurrentLine!.Text());
            Assert.Equal(96, s.Value(s.Current!.Value));
        }

        [Fact]
        public void Right_after_a_number_multiplies()
        {
            var s = Session(L(1, N("48")));
            TypeExpression.Press(s, "2");
            LinkResult.Tap(s, 1);
            Assert.Equal("2 × [1]", s.CurrentLine!.Text());
        }

        [Fact]
        public void CanPick_unrelated_result()
        {
            var s = Session(L(1, N("5")), L(3, N("7")));
            SelectLine.Select(s, 1);
            Assert.True(LinkResult.CanPick(s, 3));
        }

        [Fact]
        public void Linked_value_follows_the_source()
        {
            var s = Session(L(1, N("48")));
            LinkResult.Tap(s, 1);
            s.Sheet.Find(1)!.Tokens[0].V = "50";
            Assert.Equal(50, s.Value(2));
        }
    }

    public class Negative
    {
        [Fact]
        public void Cannot_use_a_line_built_on_the_current_one()
        {
            var s = Session(L(1, N("5")), L(2, R(1), O("+"), N("1")));
            SelectLine.Select(s, 1);
            Assert.NotNull(LinkResult.Tap(s, 2));
            Assert.Equal("5", s.Text(1));
            Assert.False(s.CanUndo);
        }

        [Fact]
        public void Own_result_does_nothing()
        {
            var s = Session(L(1, N("1"), O("+"), N("2")));
            SelectLine.Select(s, 1);
            Assert.Null(LinkResult.Tap(s, 1));
            Assert.Equal("1 + 2", s.Text(1));
        }

        [Fact]
        public void Missing_line_does_nothing()
        {
            var s = Session(L(1, N("5")));
            LinkResult.Tap(s, 42);
            Assert.Single(s.Sheet.Lines);
        }

        [Fact]
        public void CanPick_is_false_without_a_current_line_itself_or_dependents()
        {
            var s = Session(L(1, N("5")), L(2, R(1)), L(3, N("7")));
            Assert.False(LinkResult.CanPick(s, 3));
            SelectLine.Select(s, 1);
            Assert.False(LinkResult.CanPick(s, 1));
            Assert.False(LinkResult.CanPick(s, 2));
            Assert.False(LinkResult.CanPick(s, 99));
        }
    }
}
