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
using static LiveSums.Tests.S;

namespace LiveSums.Tests;

public class KeypadTests
{
    public class Positive
    {
        [Fact]
        public void Layout_has_every_key_once()
        {
            string[] expected = { "clear", "(", ")", "back", "^", "%", "neg", "÷", "7", "8", "9", "×", "4", "5", "6", "−", "1", "2", "3", "+", "0", ".", "eq" };
            Assert.Equal(expected.OrderBy(k => k), KeyLayout.All.Select(k => k.Key).OrderBy(k => k));
        }

        [Fact] public void Every_row_fills_four_columns() => Assert.All(KeyLayout.Rows, r => Assert.Equal(KeyLayout.Columns, r.Sum(k => k.Span)));

        [Theory]
        [InlineData('0', "0")] [InlineData('9', "9")] [InlineData('.', ".")] [InlineData(',', ".")]
        [InlineData('+', "+")] [InlineData('-', "−")] [InlineData('*', "×")] [InlineData('x', "×")] [InlineData('X', "×")]
        [InlineData('/', "÷")] [InlineData('^', "^")] [InlineData('%', "%")] [InlineData('(', "(")] [InlineData(')', ")")] [InlineData('=', "eq")]
        public void Typed_characters_map_to_keys(char ch, string key) => Assert.Equal(key, KeyMap.ForChar(ch));

        [Theory]
        [InlineData(Key.Enter, CalcKeys.Eq)] [InlineData(Key.Back, CalcKeys.Back)] [InlineData(Key.Delete, CalcKeys.Clear)]
        public void Special_keys_map_to_keys(Key key, string expected) => Assert.Equal(expected, KeyMap.ForKey(key));

        [Fact]
        public void Every_button_raises_its_key() => Ui.Thread.Invoke(() =>
        {
            var pad = new KeypadView();
            var pressed = new List<string>();
            pad.KeyPressed += pressed.Add;
            foreach (var def in KeyLayout.All) Ui.Click(pad.Button(def.Key));
            Assert.Equal(KeyLayout.All.Select(k => k.Key), pressed);
        });
    }

    public class Negative
    {
        [Theory]
        [InlineData('a')] [InlineData(' ')] [InlineData('#')] [InlineData('\r')]
        public void Other_characters_are_ignored(char ch) => Assert.Null(KeyMap.ForChar(ch));

        [Theory]
        [InlineData(Key.A)] [InlineData(Key.Escape)] [InlineData(Key.Tab)]
        public void Other_keys_are_ignored(Key key) => Assert.Null(KeyMap.ForKey(key));

        [Fact] public void Unknown_button_is_not_found() => Ui.Thread.Invoke(() => Assert.Throws<InvalidOperationException>(() => new KeypadView().Button("nope")));
    }
}
