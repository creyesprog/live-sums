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

namespace LiveSums.Tests.Integration;

public class ToastViewTests
{
    public class Positive
    {
        [Fact]
        public void Shows_a_message_with_an_action() => Ui.Thread.Invoke(() =>
        {
            var t = new ToastView(); bool ran = false;
            t.Show("Line deleted.", "Undo", () => ran = true);
            Assert.Equal(Visibility.Visible, t.Visibility);
            Assert.Equal(Visibility.Visible, t.Action.Visibility);
            Ui.Click(t.Action);
            Assert.True(ran);
            Assert.Equal(Visibility.Collapsed, t.Visibility);
        });
    }

    public class Negative
    {
        [Fact]
        public void Without_an_action_no_button_shows() => Ui.Thread.Invoke(() =>
        {
            var t = new ToastView();
            t.Show("Copied 5");
            Assert.Equal(Visibility.Collapsed, t.Action.Visibility);
        });

        [Fact] public void Starts_hidden() => Ui.Thread.Invoke(() => Assert.Equal(Visibility.Collapsed, new ToastView().Visibility));
    }
}
