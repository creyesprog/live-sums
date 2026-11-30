namespace LiveSums.Shared.Config;

/// <summary>The calculator's key vocabulary, shared by the keypad, the keyboard and the features.</summary>
public static class CalcKeys
{
    public const string Eq = "eq";
    public const string Back = "back";
    public const string Clear = "clear";
    public const string Negate = "neg";
    public const string Open = "(";
    public const string Close = ")";
    public const string Percent = "%";
    public const string Point = ".";

    public const string Plus = "+";
    public const string Minus = "−";
    public const string Times = "×";
    public const string Divide = "÷";
    public const string Power = "^";

    public static readonly IReadOnlyList<string> Operators = new[] { Plus, Minus, Times, Divide, Power };

    public static bool IsDigit(string key) => key.Length == 1 && (char.IsDigit(key[0]) || key == Point);
    public static bool IsOperator(string key) => Operators.Contains(key);
}
