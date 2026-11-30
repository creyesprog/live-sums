using LiveSums.Shared.Config;

namespace LiveSums.Widgets.Keypad.Model;

public enum KeyKind { Digit, Function, Operator, Equals }

public sealed record KeyDef(string Label, string Key, KeyKind Kind, int Span = 1);

/// <summary>The on-screen keypad, row by row (4 columns).</summary>
public static class KeyLayout
{
    public const int Columns = 4;

    public static readonly IReadOnlyList<IReadOnlyList<KeyDef>> Rows = new KeyDef[][]
    {
        new KeyDef[] { new("AC", CalcKeys.Clear, KeyKind.Function), new("(", CalcKeys.Open, KeyKind.Function), new(")", CalcKeys.Close, KeyKind.Function), new("⌫", CalcKeys.Back, KeyKind.Function) },
        new KeyDef[] { new("xʸ", CalcKeys.Power, KeyKind.Function), new("%", CalcKeys.Percent, KeyKind.Function), new("±", CalcKeys.Negate, KeyKind.Function), new("÷", CalcKeys.Divide, KeyKind.Operator) },
        new KeyDef[] { new("7", "7", KeyKind.Digit), new("8", "8", KeyKind.Digit), new("9", "9", KeyKind.Digit), new("×", CalcKeys.Times, KeyKind.Operator) },
        new KeyDef[] { new("4", "4", KeyKind.Digit), new("5", "5", KeyKind.Digit), new("6", "6", KeyKind.Digit), new("−", CalcKeys.Minus, KeyKind.Operator) },
        new KeyDef[] { new("1", "1", KeyKind.Digit), new("2", "2", KeyKind.Digit), new("3", "3", KeyKind.Digit), new("+", CalcKeys.Plus, KeyKind.Operator) },
        new KeyDef[] { new("0", "0", KeyKind.Digit, Span: 2), new(".", CalcKeys.Point, KeyKind.Digit), new("=", CalcKeys.Eq, KeyKind.Equals) },
    };

    public static IEnumerable<KeyDef> All => Rows.SelectMany(r => r);
}
