using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace LiveSums.Widgets.Toast.Ui;

/// <summary>A short message at the bottom of the paper, optionally with one action such as Undo.</summary>
public sealed class ToastView : Border
{
    public static readonly TimeSpan ShowFor = TimeSpan.FromSeconds(3.5);

    internal readonly TextBlock Text = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 };
    internal readonly Button Action;
    readonly DispatcherTimer timer = new() { Interval = ShowFor };
    System.Action? action;

    public ToastView()
    {
        Visibility = Visibility.Collapsed;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Bottom;
        Margin = new Thickness(16, 0, 16, 24);
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(14, 9, 14, 9);
        SetResourceReference(BackgroundProperty, "Ink");
        Text.SetResourceReference(TextBlock.ForegroundProperty, "Paper");

        Action = new Button { Style = (Style)FindResource("FlatBase"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 0, 0, 0) };
        Action.SetResourceReference(Control.ForegroundProperty, "Thread");
        Action.Click += (_, _) => { Hide(); action?.Invoke(); };

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Text);
        row.Children.Add(Action);
        Child = row;

        timer.Tick += (_, _) => Hide();
    }

    public void Show(string message, string? actionLabel = null, System.Action? onAction = null)
    {
        Text.Text = message;
        action = onAction;
        Action.Content = actionLabel;
        Action.Visibility = actionLabel == null ? Visibility.Collapsed : Visibility.Visible;
        Visibility = Visibility.Visible;
        timer.Stop(); timer.Start();
    }

    public void Hide()
    {
        timer.Stop();
        Visibility = Visibility.Collapsed;
    }
}
