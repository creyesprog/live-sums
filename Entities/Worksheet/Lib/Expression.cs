using System.Globalization;
using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Entities.Worksheet.Lib;

/// <summary>Evaluates one line's formula.</summary>
public static class Expression
{
    /// <summary>
    /// Returns null when the line has nothing to evaluate yet. Trailing operators and open brackets
    /// are ignored, so a line shows a running total while you type. Throws FormatException for a malformed line.
    /// </summary>
    public static double? Eval(IReadOnlyList<Token> src, Func<int, double?> refValue)
    {
        var t = src.ToList();
        while (t.Count > 0 && (t[^1].Kind == TokKind.Op || t[^1].Kind == TokKind.LParen)) t.RemoveAt(t.Count - 1);
        if (t.Count == 0) return null;
        var p = new Parser(t, refValue);
        double v = p.Expr();
        if (p.I < t.Count) throw new FormatException();
        return v;
    }

    sealed class Parser(List<Token> t, Func<int, double?> refValue)
    {
        public int I;
        bool IsOp(string o) => I < t.Count && t[I].Kind == TokKind.Op && t[I].V == o;

        public double Expr()
        {
            var (v, _) = Term();
            while (IsOp("+") || IsOp("−"))
            {
                string o = t[I++].V;
                var (r, pct) = Term();
                if (pct) v = o == "+" ? v * (1 + r) : v * (1 - r);   // 200 + 10% = 220
                else v = o == "+" ? v + r : v - r;
            }
            return v;
        }

        (double, bool) Term()
        {
            var (v, pct) = Unary();
            int n = 1;
            while (IsOp("×") || IsOp("÷"))
            {
                string o = t[I++].V;
                var (r, _) = Unary();
                v = o == "×" ? v * r : v / r;
                n++;
            }
            return (v, pct && n == 1);
        }

        (double, bool) Unary()
        {
            if (IsOp("−")) { I++; var (v, p) = Unary(); return (-v, p); }
            if (IsOp("+")) { I++; return Unary(); }
            return Power();
        }

        (double, bool) Power()
        {
            var (v, p) = Postfix();
            if (IsOp("^")) { I++; var (e, _) = Unary(); return (Math.Pow(v, e), false); }
            return (v, p);
        }

        (double, bool) Postfix()
        {
            double v = Primary(); bool p = false;
            while (I < t.Count && t[I].Kind == TokKind.Pct) { I++; v /= 100; p = true; }
            return (v, p);
        }

        double Primary()
        {
            if (I >= t.Count) throw new FormatException();
            var k = t[I];
            switch (k.Kind)
            {
                case TokKind.Num:
                    I++;
                    return double.TryParse(k.V, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;
                case TokKind.Ref:
                    I++;
                    return refValue(k.Id) ?? double.NaN;
                case TokKind.LParen:
                    I++;
                    var v = Expr();
                    if (I < t.Count && t[I].Kind == TokKind.RParen) I++;
                    return v;
                default:
                    throw new FormatException();
            }
        }
    }
}
