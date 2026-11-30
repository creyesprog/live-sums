using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.EditNumber.Model;
using LiveSums.Pages.Calculator.Model;
using LiveSums.Widgets.Readout.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Unit;

public class KeyRouterTests
{
    public class Positive
    {
        [Fact]
        public void Keys_go_to_the_number_being_changed()
        {
            var s = Session(L(1, N("48")));
            EditNumber.Start(s, 1, 0);
            s.Keys("5", "0");
            Assert.Equal("50", s.Text(1));
        }

        [Fact]
        public void Operator_while_changing_continues_the_line()
        {
            var s = Session(L(1, N("48"), O("×"), N("2")));
            EditNumber.Start(s, 1, 0);
            s.Keys("5", "+", "1");
            Assert.Equal("5 × 2 + 1", s.Text(1));
            Assert.Null(s.Edit);
        }

        [Fact]
        public void Without_a_change_keys_type_into_the_line() => Assert.Equal("7 + 8", Session().Keys("7", "+", "8").CurrentLine!.Text());
    }

    public class Negative
    {
        [Fact]
        public void Equals_while_changing_does_not_start_a_new_line()
        {
            var s = Session(L(1, N("48")));
            EditNumber.Start(s, 1, 0);
            s.Keys("eq");
            Assert.Single(s.Sheet.Lines);
            Assert.Null(s.Current);
        }

        [Fact] public void Unknown_key_with_nothing_selected_adds_an_empty_line_only_until_finished() => Assert.Empty(Session().Keys("nonsense", "eq").Sheet.Lines);
    }
}
