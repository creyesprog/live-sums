using LiveSums.Features.ClearSheet.Model;
using LiveSums.Features.CopyResult.Model;
using LiveSums.Features.DeleteLine.Model;
using LiveSums.Features.DismissExample.Model;
using LiveSums.Features.LabelLine.Model;
using LiveSums.Features.MoveLine.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using LiveSums.Features.Undo.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;
using SheetModel = LiveSums.Entities.Worksheet.Model.Sheet;

namespace LiveSums.Tests.Unit;

public class DeleteLineTests
{
    public class Positive
    {
        [Fact]
        public void Lines_that_used_it_keep_its_value()
        {
            var s = Session(L(1, N("6"), O("×"), N("7")), L(2, R(1), O("+"), N("1")));
            Assert.True(DeleteLine.Delete(s, 1));
            Assert.Single(s.Sheet.Lines);
            Assert.Equal("42 + 1", s.Text(2));
        }

        [Fact]
        public void Can_be_undone()
        {
            var s = Session(L(1, N("6")), L(2, R(1)));
            DeleteLine.Delete(s, 1);
            UndoHistory.Undo(s);
            Assert.Equal("[1]", s.Text(2));
        }

        [Fact]
        public void Deleting_the_current_line_deselects_it()
        {
            var s = Session(L(1, N("6")));
            SelectLine.Select(s, 1);
            DeleteLine.Delete(s, 1);
            Assert.Null(s.Current);
        }
    }

    public class Negative
    {
        [Fact]
        public void Missing_line_changes_nothing()
        {
            var s = Session(L(1, N("6")));
            Assert.False(DeleteLine.Delete(s, 9));
            Assert.False(s.CanUndo);
        }

        [Fact]
        public void Broken_line_leaves_zero_where_it_was_used()
        {
            var s = Session(L(1, N("1"), O("÷"), N("0")), L(2, R(1), O("+"), N("1")));
            DeleteLine.Delete(s, 1);
            Assert.Equal("0 + 1", s.Text(2));
        }
    }
}
