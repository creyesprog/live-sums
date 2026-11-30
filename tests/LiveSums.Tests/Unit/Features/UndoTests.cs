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

public class UndoTests
{
    public class Positive
    {
        [Fact]
        public void Steps_back_one_change_at_a_time()
        {
            var s = Session();
            TypeExpression.Press(s, "1"); TypeExpression.Press(s, "2");
            Assert.True(UndoHistory.Undo(s));
            Assert.Equal("1", s.Sheet.Lines[0].Text());
            Assert.True(UndoHistory.Undo(s));
            Assert.Empty(s.Sheet.Lines);
        }

        [Fact]
        public void Undo_deselects()
        {
            var s = Session();
            TypeExpression.Press(s, "1");
            UndoHistory.Undo(s);
            Assert.Null(s.Current);
            Assert.Null(s.Edit);
        }
    }

    public class Negative
    {
        [Fact] public void Nothing_to_undo_is_false() => Assert.False(UndoHistory.Undo(Session()));

        [Fact]
        public void Forgets_a_finished_line_that_no_longer_exists()
        {
            var s = Session();
            TypeExpression.Press(s, "1"); TypeExpression.Press(s, "eq");
            Assert.NotNull(s.Last);
            UndoHistory.Undo(s);   // back to before the line existed
            Assert.Null(s.Last);
        }
    }
}
