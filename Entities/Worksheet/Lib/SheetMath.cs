using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Entities.Worksheet.Lib;

/// <summary>Values and links across the whole worksheet.</summary>
public static class SheetMath
{
    /// <summary>Returns a function giving each line's value. Linked lines are computed once; a loop gives NaN.</summary>
    public static Func<int, double?> Evaluator(Sheet sheet)
    {
        var memo = new Dictionary<int, double?>();
        var stack = new HashSet<int>();
        double? Get(int id)
        {
            if (memo.TryGetValue(id, out var m)) return m;
            var line = sheet.Find(id);
            if (line == null || stack.Contains(id)) return double.NaN;
            stack.Add(id);
            double? v;
            try { v = Expression.Eval(line.Tokens, Get); } catch (FormatException) { v = double.NaN; }
            stack.Remove(id);
            memo[id] = v;
            return v;
        }
        return Get;
    }

    /// <summary>True when line <paramref name="a"/> is, or is built on, line <paramref name="b"/>.</summary>
    public static bool DependsOn(Sheet sheet, int a, int b, HashSet<int>? seen = null)
    {
        if (a == b) return true;
        seen ??= new HashSet<int>();
        if (!seen.Add(a)) return false;
        var line = sheet.Find(a);
        return line != null && line.Tokens.Any(t => t.Kind == TokKind.Ref && DependsOn(sheet, t.Id, b, seen));
    }
}
