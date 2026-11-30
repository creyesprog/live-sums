using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.EditNumber.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class EditNumberTests
{
    static SheetSession Editing(string number = "48")
    {
        var s = Session(L(1, N(number)));
        Assert.True(EditNumber.Start(s, 1, 0));
        return s;
    }

    static void Press(SheetSession s, params string[] keys) { foreach (var k in keys) Assert.True(EditNumber.TryPress(s, k)); }

    public class Positive
    {
        [Fact]
        public void Changing_a_number_updates_every_line_built_on_it()
        {
            var s = new SheetSession(LiveSums.Entities.Worksheet.Model.Sheet.CreateExample());
            EditNumber.Start(s, 1, 0);
            Press(s, "5", "0");
            Assert.Equal(1875, s.Value(3));
            Assert.Equal(90000, s.Value(4));
            Assert.Equal(19800, s.Value(5));
            Assert.Equal(5850, s.Value(6)!.Value, 6);
        }

        [Fact] public void First_digit_replaces_the_number() { var s = Editing(); Press(s, "7"); Assert.Equal("7", s.Text(1)); }
        [Fact] public void Point_first_replaces_with_zero_point() { var s = Editing(); Press(s, ".", "5"); Assert.Equal("0.5", s.Text(1)); }
        [Fact] public void Later_digits_extend() { var s = Editing(); Press(s, "1", "2"); Assert.Equal("12", s.Text(1)); }
        [Fact] public void Backspace() { var s = Editing("480"); Press(s, "back"); Assert.Equal("48", s.Text(1)); }
        [Fact] public void Sign() { var s = Editing(); Press(s, "neg"); Assert.Equal("-48", s.Text(1)); }
        [Fact] public void Clear_then_type() { var s = Editing(); Press(s, "clear", "9"); Assert.Equal("9", s.Text(1)); }

        [Fact]
        public void Equals_finishes()
        {
            var s = Editing();
            Press(s, "5", "eq");
            Assert.Null(s.Edit);
            Assert.Null(s.Current);
        }

        [Fact]
        public void Whole_change_undoes_in_one_step()
        {
            var s = Editing();
            Press(s, "5", "0", "0");
            Assert.Equal(1, s.UndoDepth);
        }

        [Fact]
        public void Start_on_a_number_inside_a_formula()
        {
            var s = Session(L(1, N("150000"), O("+"), N("5")));
            Assert.True(EditNumber.Start(s, 1, 2));
            Assert.Equal(2, s.Edit!.Ti);
            Assert.Equal(1, s.Current);
        }

        [Fact]
        public void Target_is_the_number_being_changed() => Assert.Equal("48", EditNumber.Target(Editing())!.V);
    }

    public class Negative
    {
        [Fact]
        public void Only_numbers_can_be_changed()
        {
            var s = Session(L(1, N("1"), O("+"), N("2")));
            Assert.False(EditNumber.Start(s, 1, 1));
            Assert.Null(s.Edit);
            Assert.False(s.CanUndo);
        }

        [Fact] public void Missing_line_cannot_be_changed() => Assert.False(EditNumber.Start(Session(), 5, 0));
        [Fact] public void Out_of_range_token_cannot_be_changed() => Assert.False(EditNumber.Start(Session(L(1, N("1"))), 1, 3));
        [Fact] public void Keys_are_not_taken_when_nothing_is_being_changed() => Assert.False(EditNumber.TryPress(Session(L(1, N("1"))), "5"));
        [Fact] public void Target_is_null_when_not_changing() => Assert.Null(EditNumber.Target(Session()));
        [Fact] public void Backspace_to_nothing_gives_zero() { var s = Editing("4"); Press(s, "back"); Assert.Equal("0", s.Text(1)); }
        [Fact] public void Second_point_ignored() { var s = Editing(); Press(s, "1", ".", "2", "."); Assert.Equal("1.2", s.Text(1)); }

        [Fact]
        public void Operator_ends_the_change_and_is_not_used()
        {
            var s = Editing();
            Assert.False(EditNumber.TryPress(s, "+"));
            Assert.Null(s.Edit);
            Assert.Equal(1, s.Current);
            Assert.Equal("48", s.Text(1));
        }

        [Fact]
        public void Deleted_line_ends_the_change()
        {
            var s = Editing();
            s.Sheet.Lines.Clear();
            Assert.False(EditNumber.TryPress(s, "5"));
            Assert.Null(s.Edit);
        }
    }
}
