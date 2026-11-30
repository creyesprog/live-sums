using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveSums.Widgets.Keypad.Model;

namespace LiveSums.Widgets.Keypad.Ui;

/// <summary>The on-screen keypad. Raises <see cref="KeyPressed"/> with a key from CalcKeys.</summary>
public sealed class KeypadView : UserControl
{
    internal readonly Grid KeyGrid = new();

    public event Action<string>? KeyPressed;

    public KeypadView()
    {
        Content = KeyGrid;
        for (int i = 0; i < KeyLayout.Columns; i++) KeyGrid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int r = 0; r < KeyLayout.Rows.Count; r++)
        {
            KeyGrid.RowDefinitions.Add(new RowDefinition());
            int col = 0;
            foreach (var def in KeyLayout.Rows[r])
            {
                var b = new Button { Content = def.Label, Style = (Style)FindResource("Key"), Uid = def.Key };
                switch (def.Kind)
                {
                    case KeyKind.Function:
                        b.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); b.FontSize = 16; b.SetResourceReference(ForegroundProperty, "InkSoft");
                        break;
                    case KeyKind.Operator:
                        b.SetResourceReference(BackgroundProperty, "KeyOp"); b.FontSize = 24;
                        break;
                    case KeyKind.Equals:
                        b.SetResourceReference(BackgroundProperty, "KeyEq"); b.SetResourceReference(ForegroundProperty, "KeyEqFg"); b.FontSize = 26;
                        break;
                }
                Grid.SetRow(b, r); Grid.SetColumn(b, col); Grid.SetColumnSpan(b, def.Span);
                string key = def.Key;
                b.Click += (_, _) => KeyPressed?.Invoke(key);
                KeyGrid.Children.Add(b);
                col += def.Span;
            }
        }
    }

    internal Button Button(string key) => KeyGrid.Children.OfType<Button>().Single(b => b.Uid == key);
}
