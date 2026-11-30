using System.Windows.Input;
using LiveSums.Shared.Config;

namespace LiveSums.Widgets.Keypad.Model;

/// <summary>Maps the physical keyboard onto keypad keys.</summary>
public static class KeyMap
{
    /// <summary>A typed character's keypad key, or null when the calculator ignores it.</summary>
    public static string? ForChar(char ch) => ch switch
    {
        >= '0' and <= '9' => ch.ToString(),
        '.' or ',' => CalcKeys.Point,
        '+' => CalcKeys.Plus, '-' => CalcKeys.Minus, '*' or 'x' or 'X' => CalcKeys.Times, '/' => CalcKeys.Divide,
        '^' => CalcKeys.Power, '%' => CalcKeys.Percent, '(' => CalcKeys.Open, ')' => CalcKeys.Close, '=' => CalcKeys.Eq,
        _ => null,
    };

    /// <summary>A non-character key's keypad key (Enter, Backspace, Delete), or null.</summary>
    public static string? ForKey(Key key) => key switch
    {
        Key.Enter => CalcKeys.Eq,
        Key.Back => CalcKeys.Back,
        Key.Delete => CalcKeys.Clear,
        _ => null,
    };
}
