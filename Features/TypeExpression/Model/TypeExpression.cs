using LiveSums.Entities.Worksheet.Model;
using LiveSums.Shared.Config;

namespace LiveSums.Features.TypeExpression.Model;

/// <summary>Typing keys into a line: digits, operators, brackets, %, ±, backspace, clear, and = to finish.</summary>
public static class TypeExpression
{
    /// <summary>
    /// A key typed while no number is being changed. Starts a new line when none is current;
    /// an operator right after finishing a line continues from that line's result.
    /// </summary>
    public static void Press(SheetSession s, string key)
    {
        if (key == CalcKeys.Eq) { s.CommitCurrent(); s.InsertAt = null; return; }

        var c = s.CurrentLine;
        if (c == null)
        {
            if (key is CalcKeys.Back or CalcKeys.Clear or CalcKeys.Close or CalcKeys.Percent) return;
            s.Snapshot();
            bool cont = CalcKeys.IsOperator(key) && s.Last is int l && s.Sheet.Find(l) != null;
            c = s.NewLine();
            if (cont) c.Tokens.Add(Token.Ref(s.Last!.Value));   // "+ 5" right after a line continues from its result
        }
        else s.Snapshot();

        ApplyKey(c, key);
    }

    /// <summary>Applies one key to the end of a line.</summary>
    public static void ApplyKey(Line c, string key)
    {
        var L = c.LastToken;
        if (CalcKeys.IsDigit(key))
        {
            if (L is { Kind: TokKind.Num }) L.AppendDigit(key);
            else { c.EnsureOperand(); c.Tokens.Add(Token.Num(key == CalcKeys.Point ? "0." : key)); }
        }
        else if (CalcKeys.IsOperator(key))
        {
            if (L == null || L.Kind == TokKind.LParen) { if (key == CalcKeys.Minus) c.Tokens.Add(Token.Op(CalcKeys.Minus)); return; }
            if (L.Kind == TokKind.Op)
            {
                // "5 × −" starts a negative number; otherwise the new operator replaces the old one.
                if (key == CalcKeys.Minus && L.V != CalcKeys.Minus && L.V != CalcKeys.Plus) { c.Tokens.Add(Token.Op(CalcKeys.Minus)); return; }
                c.Tokens.RemoveAt(c.Tokens.Count - 1);
                if (c.LastToken is { Kind: TokKind.Op }) c.Tokens.RemoveAt(c.Tokens.Count - 1);
                if (c.LastToken is { IsValueEnd: true }) c.Tokens.Add(Token.Op(key));
                else if (key == CalcKeys.Minus) c.Tokens.Add(Token.Op(CalcKeys.Minus));
                return;
            }
            c.Tokens.Add(Token.Op(key));
        }
        else if (key == CalcKeys.Open) { c.EnsureOperand(); c.Tokens.Add(Token.LP()); }
        else if (key == CalcKeys.Close) { if (c.OpenBrackets > 0 && L is { IsValueEnd: true }) c.Tokens.Add(Token.RP()); }
        else if (key == CalcKeys.Percent) { if (L is { IsValueEnd: true } && L.Kind != TokKind.Pct) c.Tokens.Add(Token.Pct()); }
        else if (key == CalcKeys.Negate)
        {
            if (L is { Kind: TokKind.Num }) L.V = L.V.StartsWith('-') ? L.V[1..] : "-" + L.V;
            else if (L is { IsValueEnd: true }) { c.Tokens.Add(Token.Op(CalcKeys.Times)); c.Tokens.Add(Token.Num("-1")); }
            else c.Tokens.Add(Token.Num("-0"));
        }
        else if (key == CalcKeys.Back)
        {
            if (L == null) return;
            if (L.Kind == TokKind.Num && L.V.Length > 1 && L.V != "-0") { L.V = L.V[..^1]; if (L.V == "-") L.V = "-0"; }
            else c.Tokens.RemoveAt(c.Tokens.Count - 1);
        }
        else if (key == CalcKeys.Clear) c.Tokens.Clear();
    }
}
