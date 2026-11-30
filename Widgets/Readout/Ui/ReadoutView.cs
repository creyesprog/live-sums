using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Widgets.Readout.Model;

namespace LiveSums.Widgets.Readout.Ui;

/// <summary>The large result above the keypad, with a hint or the line's label.</summary>
public sealed class ReadoutView : UserControl
{
    internal readonly TextBlock What = new() { HorizontalAlignment = HorizontalAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis };
    internal readonly TextBlock Big = new()
    {
        FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 40, FontWeight = FontWeights.SemiBold,
        HorizontalAlignment = HorizontalAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis,
    };

    public ReadoutView()
    {
        What.SetResourceReference(TextBlock.ForegroundProperty, "InkSoft");
        var panel = new StackPanel { Margin = new Thickness(4, 0, 4, 10), HorizontalAlignment = HorizontalAlignment.Right };
        panel.Children.Add(What);
        panel.Children.Add(Big);
        Content = panel;
    }

    public void Update(SheetSession s)
    {
        var (what, big) = ReadoutText.Describe(s);
        What.Text = what;
        Big.Text = big;
    }
}
