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

public class ClearSheetTests
{
    public class Positive
    {
        [Fact]
        public void Empties_everything_and_can_be_undone()
        {
            var s = new LiveSums.Entities.Worksheet.Model.SheetSession(SheetModel.CreateExample());
            Assert.True(ClearSheet.Clear(s));
            Assert.Empty(s.Sheet.Lines);
            Assert.False(s.Sheet.Example);
            UndoHistory.Undo(s);
            Assert.Equal(6, s.Sheet.Lines.Count);
        }

        [Fact]
        public void Deselects_everything()
        {
            var s = Session(L(1, N("1")));
            SelectLine.Select(s, 1);
            ClearSheet.Clear(s);
            Assert.Null(s.Current);
            Assert.Null(s.Last);
        }
    }

    public class Negative
    {
        [Fact]
        public void Already_empty_sheet_is_left_alone()
        {
            var s = Session();
            Assert.False(ClearSheet.Clear(s));
            Assert.False(s.CanUndo);
        }
    }
}
