using System.Windows;
using System.Windows.Media;
using LiveSums.Shared.Config;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;
using Xunit;

namespace LiveSums.Tests.Unit;

public class ThemeTests
{
    public class Positive
    {
        [Fact]
        public void Light_and_dark_define_the_same_colours() =>
            Assert.Equal(Theme.Light.Keys.OrderBy(k => k), Theme.Dark.Keys.OrderBy(k => k));

        [Fact]
        public void Apply_adds_every_brush()
        {
            var r = new ResourceDictionary();
            Theme.Apply(r, dark: false);
            foreach (var key in Theme.Light.Keys) Assert.IsType<SolidColorBrush>(r[key]);
        }

        [Fact]
        public void Dark_swaps_the_colours()
        {
            var light = new ResourceDictionary(); Theme.Apply(light, dark: false);
            var dark = new ResourceDictionary(); Theme.Apply(dark, dark: true);
            Assert.True(Theme.IsDark);
            foreach (var key in new[] { "Paper", "Ink", "Thread", "Panel", "KeyBg", "Sel", "Danger" })
                Assert.NotEqual(((SolidColorBrush)light[key]).Color, ((SolidColorBrush)dark[key]).Color);
            Theme.Apply(new ResourceDictionary(), dark: false);
        }
    }

    public class Negative
    {
        [Fact]
        public void Every_colour_is_valid_hex()
        {
            foreach (var hex in Theme.Light.Values.Concat(Theme.Dark.Values))
                Assert.Matches("^#([0-9A-F]{6}|[0-9A-F]{8})$", hex);
        }

        [Fact]
        public void Applying_light_resets_dark_flag()
        {
            Theme.Apply(new ResourceDictionary(), dark: true);
            Theme.Apply(new ResourceDictionary(), dark: false);
            Assert.False(Theme.IsDark);
        }
    }
}
