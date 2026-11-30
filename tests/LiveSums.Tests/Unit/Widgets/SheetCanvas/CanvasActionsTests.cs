using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using LiveSums.Shared.Config;
using LiveSums.Widgets.Keypad.Model;
using LiveSums.Widgets.Keypad.Ui;
using LiveSums.Widgets.Readout.Model;
using LiveSums.Widgets.SheetCanvas.Model;
using LiveSums.Widgets.Toast.Ui;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class CanvasActionsTests
{
    public class Positive
    {
        [Fact]
        public void Lone_number_while_typing_another_line_is_linked()
        {
            var s = Session(L(1, "Scrolls", N("420000")));
            TypeExpression.Press(s, "2"); TypeExpression.Press(s, "×");
            CanvasActions.TapNumber(s, 1, 0);
            Assert.Null(s.Edit);
            Assert.EndsWith("× [1]", s.CurrentLine!.Text());
        }

        [Fact]
        public void Lone_number_with_nothing_selected_is_changed()
        {
            var s = Session(L(1, N("420000")));
            CanvasActions.TapNumber(s, 1, 0);
            Assert.NotNull(s.Edit);
        }

        [Fact]
        public void Number_inside_a_formula_is_changed_even_while_typing()
        {
            var s = Session(L(1, N("150000"), O("+"), N("5")));
            TypeExpression.Press(s, "9");
            CanvasActions.TapNumber(s, 1, 2);
            Assert.Equal(2, s.Edit!.Ti);
        }

        [Fact]
        public void Drop_on_a_line_moves_it_into_the_formula_in_one_undo_step()
        {
            var s = ArcStaff();
            LiveSums.Features.MoveLine.Model.MoveLine.Start(s);
            LiveSums.Features.MoveLine.Model.MoveLine.To(s, 2, 60, 30);
            Assert.Equal("Moved Scrolls into Arc Staff.", CanvasActions.Drop(s, 2, 24, 120, 1));
            Assert.Equal("150000 + 420000", s.Text(1));
            LiveSums.Features.Undo.Model.UndoHistory.Undo(s);
            Assert.Equal(2, s.Sheet.Lines.Count);
        }

        [Fact]
        public void Drop_on_paper_snaps_into_place()
        {
            var s = Session(L(1, N("5")));
            LiveSums.Features.MoveLine.Model.MoveLine.To(s, 1, 101, 203);
            Assert.Null(CanvasActions.Drop(s, 1, 24, 24, null));
            Assert.Equal((100d, 204d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }
    }

    public class Negative
    {
        [Fact]
        public void Refused_drop_puts_the_line_back()
        {
            var s = ArcStaff();
            LiveSums.Features.MoveLine.Model.MoveLine.To(s, 1, 300, 300);
            Assert.Contains("can't go inside", CanvasActions.Drop(s, 1, 24, 24, 2));
            Assert.Equal((24d, 24d), (s.Sheet.Find(1)!.X, s.Sheet.Find(1)!.Y));
        }

        [Fact] public void Tapping_a_missing_line_does_nothing() => Assert.Null(CanvasActions.TapNumber(Session(), 3, 0));

        [Fact]
        public void Tapping_an_operator_position_does_not_start_changing()
        {
            var s = Session(L(1, N("1"), O("+"), N("2")));
            CanvasActions.TapNumber(s, 1, 1);
            Assert.Null(s.Edit);
        }
    }
}
