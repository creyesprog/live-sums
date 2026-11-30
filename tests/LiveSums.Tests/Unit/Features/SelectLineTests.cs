using LiveSums.Features.LinkResult.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class SelectLineTests
{
    public class Positive
    {
        [Fact]
        public void Select_makes_a_line_current_and_typing_continues_it()
        {
            var s = Session(L(1, N("5")), L(2, N("6")));
            Assert.True(SelectLine.Select(s, 2));
            TypeExpression.Press(s, "7");
            Assert.Equal("67", s.Text(2));
        }

        [Fact]
        public void Selecting_another_line_finishes_the_current_one()
        {
            var s = Session(L(1, N("5")));
            TypeExpression.Press(s, "9");
            int typed = s.Current!.Value;
            SelectLine.Select(s, 1);
            Assert.Equal(typed, s.Last);
        }

        [Fact]
        public void Clicking_paper_marks_the_next_spot_on_the_grid()
        {
            var s = Session();
            SelectLine.ClickPaper(s, 612, 270);
            Assert.Equal((600d, 240d), s.InsertAt);
            TypeExpression.Press(s, "5");
            Assert.Equal((600d, 240d), (s.Sheet.Lines[0].X, s.Sheet.Lines[0].Y));
        }

        [Fact]
        public void Escape_finishes_and_forgets_the_spot()
        {
            var s = Session();
            SelectLine.ClickPaper(s, 600, 300);
            SelectLine.Escape(s);
            Assert.Null(s.InsertAt);
        }
    }

    public class Negative
    {
        [Fact] public void Missing_line_cannot_be_selected() => Assert.False(SelectLine.Select(Session(), 3));
        [Fact] public void Clicking_paper_near_the_edge_stays_on_the_paper() { var s = Session(); SelectLine.ClickPaper(s, 0, 0); Assert.Equal((8d, 8d), s.InsertAt); }

        [Fact]
        public void Clicking_paper_while_typing_only_finishes_the_line()
        {
            var s = Session();
            TypeExpression.Press(s, "5");
            SelectLine.ClickPaper(s, 600, 300);
            Assert.Null(s.Current);
            Assert.Null(s.InsertAt);
        }

        [Fact]
        public void Escape_with_nothing_selected_does_nothing()
        {
            var s = Session(L(1, N("5")));
            SelectLine.Escape(s);
            Assert.Single(s.Sheet.Lines);
            Assert.False(s.CanUndo);
        }
    }
}
