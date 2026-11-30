using LiveSums.Features.MoveIntoFormula.Model;
using LiveSums.Features.Undo.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class MoveIntoFormulaTests
{
    public class Positive
    {
        [Fact]
        public void Your_case_scrolls_into_arc_staff_replaces_the_link()
        {
            var s = ArcStaff();
            var (moved, msg) = MoveIntoFormula.Move(s, 2, 1);
            Assert.True(moved);
            Assert.Equal("Moved Scrolls into Arc Staff.", msg);
            Assert.Single(s.Sheet.Lines);
            Assert.Equal("150000 + 420000", s.Text(1));
            Assert.Equal(570000, s.Value(1));
        }

        [Fact]
        public void The_moved_number_remembers_its_label()
        {
            var s = ArcStaff();
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("Scrolls", s.Sheet.Find(1)!.Tokens[2].Note);
        }

        [Fact]
        public void Unlinked_line_is_added_with_plus()
        {
            var s = Session(L(1, "Arc Staff", N("150000")), L(2, "Scrolls", N("420000")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("150000 + 420000", s.Text(1));
        }

        [Fact]
        public void Formula_line_goes_in_brackets_and_keeps_precedence()
        {
            var s = Session(L(1, N("2"), O("×"), R(2)), L(2, N("3"), O("+"), N("4")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("2 × ( 3 + 4 )", s.Text(1));
            Assert.Equal(14, s.Value(1));
        }

        [Fact]
        public void Every_link_to_it_is_replaced()
        {
            var s = Session(L(1, R(2), O("+"), R(2)), L(2, N("5")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("5 + 5", s.Text(1));
        }

        [Fact]
        public void Moved_line_brings_its_own_links()
        {
            var s = Session(L(1, N("100")), L(2, R(1), O("×"), N("2")), L(3, N("1"), O("+"), R(2)));
            MoveIntoFormula.Move(s, 2, 3);
            Assert.Equal("1 + ( [1] × 2 )", s.Text(3));
            Assert.Equal(201, s.Value(3));
        }

        [Fact]
        public void Other_lines_that_used_it_keep_its_value()
        {
            var s = Session(L(1, N("10"), O("+"), R(2)), L(2, N("5")), L(3, R(2), O("×"), N("2")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("5 × 2", s.Text(3));
        }

        [Fact]
        public void Target_ending_in_an_operator_takes_it_directly()
        {
            var s = Session(L(1, N("10"), O("×")), L(2, N("3")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("10 × 3", s.Text(1));
        }

        [Fact]
        public void Can_be_undone_and_selects_the_target()
        {
            var s = ArcStaff();
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal(1, s.Current);
            UndoHistory.Undo(s);
            Assert.Equal("150000 + [2]", s.Text(1));
        }

        [Fact] public void CanDrop_onto_a_line_it_does_not_depend_on() => Assert.True(MoveIntoFormula.CanDrop(ArcStaff(), 2, 1));
    }

    public class Negative
    {
        [Fact]
        public void Cannot_move_a_line_into_one_it_is_built_on()
        {
            var s = ArcStaff();
            var (moved, msg) = MoveIntoFormula.Move(s, 1, 2);
            Assert.False(moved);
            Assert.Contains("can't go inside", msg);
            Assert.Equal(2, s.Sheet.Lines.Count);
            Assert.False(s.CanUndo);
        }

        [Fact] public void Cannot_move_into_itself() => Assert.False(MoveIntoFormula.Move(ArcStaff(), 1, 1).Moved);
        [Fact] public void Missing_lines_are_refused() => Assert.False(MoveIntoFormula.Move(ArcStaff(), 2, 9).Moved);

        [Fact]
        public void CanDrop_refuses_dependents_itself_and_missing()
        {
            var s = ArcStaff();
            Assert.False(MoveIntoFormula.CanDrop(s, 1, 2));
            Assert.False(MoveIntoFormula.CanDrop(s, 1, 1));
            Assert.False(MoveIntoFormula.CanDrop(s, 1, 99));
            Assert.False(MoveIntoFormula.CanDrop(s, 99, 1));
        }

        [Fact]
        public void Unfinished_line_is_tidied_before_moving()
        {
            var s = Session(L(1, N("10")), L(2, LiveSums.Entities.Worksheet.Model.Token.LP(), N("3"), O("+"), N("4"), O("×")));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Equal("10 + ( ( 3 + 4 ) )", s.Text(1));
            Assert.Equal(17, s.Value(1));
        }

        [Fact]
        public void Empty_line_just_disappears()
        {
            var s = Session(L(1, N("10")), L(2));
            MoveIntoFormula.Move(s, 2, 1);
            Assert.Single(s.Sheet.Lines);
            Assert.Equal("10", s.Text(1));
        }

        [Fact]
        public void Message_says_this_line_when_unlabelled() =>
            Assert.Equal("Moved this line into this line.", MoveIntoFormula.Move(Session(L(1, N("1")), L(2, N("2"))), 2, 1).Message);
    }
}
