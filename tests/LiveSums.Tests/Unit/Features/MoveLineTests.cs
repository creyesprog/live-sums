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

public class MoveLineTests
{
    public class Positive
    {
        [Fact]
        public void Moves_and_snaps_to_4px()
        {
            var s = Session(L(1, N("5")));
            MoveLine.Start(s);
            MoveLine.To(s, 1, 101, 203);
            MoveLine.End(s, 1);
            Assert.Equal((100d, 204d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }

        [Fact]
        public void A_whole_drag_is_one_undo_step()
        {
            var s = Session(L(1, N("5")));
            MoveLine.Start(s);
            MoveLine.To(s, 1, 100, 100);
            MoveLine.To(s, 1, 200, 200);
            MoveLine.End(s, 1);
            UndoHistory.Undo(s);
            Assert.Equal((24d, 24d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }

        [Fact]
        public void ReturnTo_puts_it_back()
        {
            var s = Session(L(1, N("5")));
            MoveLine.To(s, 1, 300, 300);
            MoveLine.ReturnTo(s, 1, 24, 24);
            Assert.Equal((24d, 24d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }
    }

    public class Negative
    {
        [Fact]
        public void Cannot_be_dragged_off_the_paper()
        {
            var s = Session(L(1, N("5")));
            MoveLine.To(s, 1, -50, -50);
            Assert.Equal((4d, 4d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }

        [Fact]
        public void Missing_line_is_refused()
        {
            var s = Session();
            Assert.False(MoveLine.To(s, 1, 10, 10));
            Assert.False(MoveLine.End(s, 1));
            Assert.False(MoveLine.ReturnTo(s, 1, 10, 10));
        }
    }
}
