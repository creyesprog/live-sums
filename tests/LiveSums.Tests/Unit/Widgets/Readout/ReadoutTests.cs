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

public class ReadoutTests
{
    public class Positive
    {
        [Fact]
        public void Shows_the_current_lines_value()
        {
            var s = Session();
            TypeExpression.Press(s, "6"); TypeExpression.Press(s, "×"); TypeExpression.Press(s, "7");
            Assert.Equal((ReadoutText.PickHint, "42"), ReadoutText.Describe(s));
        }

        [Fact]
        public void Shows_the_label_when_there_is_one()
        {
            var s = Session(L(1, "Scrolls", N("420000")));
            SelectLine.Select(s, 1);
            Assert.Equal(("Scrolls", "420,000"), ReadoutText.Describe(s));
        }

        [Fact]
        public void Shows_the_number_being_changed()
        {
            var s = Session(L(1, N("48")));
            LiveSums.Features.EditNumber.Model.EditNumber.Start(s, 1, 0);
            Assert.Equal((ReadoutText.Changing, "48"), ReadoutText.Describe(s));
        }

        [Fact]
        public void Shows_the_last_finished_result()
        {
            var s = Session();
            TypeExpression.Press(s, "5"); TypeExpression.Press(s, "eq");
            Assert.Equal((ReadoutText.StartHint, "5"), ReadoutText.Describe(s));
        }
    }

    public class Negative
    {
        [Fact] public void Empty_sheet_invites_typing() => Assert.Equal((ReadoutText.EmptyHint, ""), ReadoutText.Describe(Session()));

        [Fact]
        public void Empty_current_line_shows_zero()
        {
            var s = Session(L(1));
            SelectLine.Select(s, 1);
            Assert.Equal("0", ReadoutText.Describe(s).Big);
        }
    }
}
