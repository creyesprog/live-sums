using System.Globalization;

namespace LiveSums.Shared.Lib;

/// <summary>Number formatting for display and copying.</summary>
public static class Fmt
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Formats a number exactly as typed, adding thousands separators.</summary>
    public static string Typed(string v)
    {
        string sign = "";
        if (v.StartsWith('-')) { sign = "−"; v = v[1..]; }
        var parts = v.Split('.');
        string a = parts[0].Length == 0 ? "0" : parts[0];
        if (a.All(char.IsDigit) && a.Length > 3)
            a = long.TryParse(a, out var n) ? n.ToString("#,0", Inv) : a;
        return sign + a + (parts.Length > 1 ? "." + parts[1] : "");
    }

    /// <summary>Formats a result: thousands separators, at most 10 decimals, floating-point noise removed.</summary>
    public static string Value(double? n)
    {
        if (n == null) return "";
        double v = n.Value;
        if (double.IsNaN(v) || double.IsInfinity(v)) return "Error";
        if (v == 0) return "0";
        double a = Math.Abs(v);
        string s = a >= 1e15 || a < 1e-9
            ? v.ToString("0.#######E+0", Inv)
            : double.Parse(v.ToString("G12", Inv), Inv).ToString("#,0.##########", Inv);
        return s.Replace('-', '−');
    }

    /// <summary>A plain number for the clipboard, e.g. 570000.</summary>
    public static string Plain(double v) => v.ToString("G12", Inv);

    public static bool IsError(double? v) => v is double d && (double.IsNaN(d) || double.IsInfinity(d));
}
