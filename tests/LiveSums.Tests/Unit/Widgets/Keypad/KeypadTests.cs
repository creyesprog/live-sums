using System.Windows.Input;
using LiveSums.Shared.Config;
using LiveSums.Widgets.Keypad.Model;
using Xunit;

namespace LiveSums.Tests.Unit;

/// <summary>The keypad's layout and keyboard mapping (the buttons themselves are integration-tested).</summary>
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
    }

    public class Negative
    {
        [Theory]
        [InlineData('a')] [InlineData(' ')] [InlineData('#')] [InlineData('\r')]
        public void Other_characters_are_ignored(char ch) => Assert.Null(KeyMap.ForChar(ch));

        [Theory]
        [InlineData(Key.A)] [InlineData(Key.Escape)] [InlineData(Key.Tab)]
        public void Other_keys_are_ignored(Key key) => Assert.Null(KeyMap.ForKey(key));

        [Fact] public void Every_key_is_unique() => Assert.Equal(KeyLayout.All.Count(), KeyLayout.All.Select(k => k.Key).Distinct().Count());
    }
}
