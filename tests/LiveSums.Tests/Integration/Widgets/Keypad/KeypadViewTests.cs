using LiveSums.Tests.Support;
using LiveSums.Widgets.Keypad.Model;
using LiveSums.Widgets.Keypad.Ui;
using Xunit;

namespace LiveSums.Tests.Integration;

/// <summary>The keypad's real WPF buttons, built from the layout.</summary>
public class KeypadViewTests
{
    public class Positive
    {
        [Fact]
        public void Every_button_raises_its_key() => Ui.Thread.Invoke(() =>
        {
            var pad = new KeypadView();
            var pressed = new List<string>();
            pad.KeyPressed += pressed.Add;
            foreach (var def in KeyLayout.All) Ui.Click(pad.Button(def.Key));
            Assert.Equal(KeyLayout.All.Select(k => k.Key), pressed);
        });

        [Fact]
        public void Buttons_show_their_labels() => Ui.Thread.Invoke(() =>
        {
            var pad = new KeypadView();
            foreach (var def in KeyLayout.All) Assert.Equal(def.Label, Ui.Text(pad.Button(def.Key)));
        });
    }

    public class Negative
    {
        [Fact] public void Unknown_button_is_not_found() => Ui.Thread.Invoke(() => Assert.Throws<InvalidOperationException>(() => new KeypadView().Button("nope")));

        [Fact]
        public void Buttons_never_take_keyboard_focus() => Ui.Thread.Invoke(() =>
            Assert.All(new KeypadView().KeyGrid.Children.OfType<System.Windows.Controls.Button>(), b => Assert.False(b.Focusable)));
    }
}
