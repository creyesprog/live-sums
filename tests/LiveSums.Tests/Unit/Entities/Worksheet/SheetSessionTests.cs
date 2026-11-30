using System.IO;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class SheetSessionTests
{
    public class Positive
    {
        [Fact]
        public void NewLine_goes_below_the_lowest_and_becomes_current()
        {
            var s = Session(L(1, N("1")));
            var line = s.NewLine();
            Assert.Equal(line.Id, s.Current);
            Assert.True(line.Y > 24);
        }

        [Fact]
        public void NewLine_uses_the_chosen_spot_once()
        {
            var s = Session();
            s.InsertAt = (300, 400);
            var a = s.NewLine();
            Assert.Equal((300d, 400d), (a.X, a.Y));
            Assert.Null(s.InsertAt);
        }

        [Fact]
        public void NewLine_uses_the_canvas_placement()
        {
            var s = Session(); s.PlaceNext = () => (50, 60);
            Assert.Equal((50d, 60d), (s.NewLine().X, s.Sheet.Lines[0].Y));
        }

        [Fact]
        public void Commit_remembers_the_finished_line()
        {
            var s = Session(L(1, N("1")));
            s.Current = 1;
            s.CommitCurrent();
            Assert.Null(s.Current);
            Assert.Equal(1, s.Last);
        }

        [Fact]
        public void Snapshot_and_restore()
        {
            var s = Session(L(1, N("1")));
            s.Snapshot();
            s.Sheet.Lines.Clear();
            Assert.True(s.RestoreSnapshot());
            Assert.Single(s.Sheet.Lines);
        }
    }

    public class Negative
    {
        [Fact]
        public void Committing_an_empty_line_removes_it()
        {
            var s = Session();
            s.NewLine();
            s.CommitCurrent();
            Assert.Empty(s.Sheet.Lines);
            Assert.Null(s.Last);
        }

        [Fact] public void Restore_with_no_history_is_false() => Assert.False(Session().RestoreSnapshot());

        [Fact]
        public void History_is_capped()
        {
            var s = Session();
            for (int i = 0; i < SheetSession.UndoLimit + 50; i++) s.Snapshot();
            Assert.Equal(SheetSession.UndoLimit, s.UndoDepth);
        }

        [Fact]
        public void Removing_the_selected_line_forgets_it()
        {
            var s = Session(L(1, N("1")));
            s.Current = 1; s.Last = 1;
            s.RemoveLine(1);
            Assert.Null(s.Current);
            Assert.Null(s.Last);
        }

        [Fact] public void Value_of_missing_line_is_nan() => Assert.True(double.IsNaN(Session().Value(3)!.Value));
    }
}
