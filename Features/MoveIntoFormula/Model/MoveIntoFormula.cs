using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.MoveIntoFormula.Model;

/// <summary>Dropping a line onto another line puts it inside that line's formula.</summary>
public static class MoveIntoFormula
{
    /// <summary>True when dropping <paramref name="src"/> on <paramref name="dst"/> would be accepted.</summary>
    public static bool CanDrop(SheetSession s, int src, int dst) =>
        src != dst && s.Sheet.Find(src) != null && s.Sheet.Find(dst) != null && !SheetMath.DependsOn(s.Sheet, src, dst);

    /// <summary>
    /// Moves line <paramref name="srcId"/> into the formula of line <paramref name="dstId"/> and removes it.
    /// Where the formula already links to it, each link is replaced by its contents; otherwise it is added with +.
    /// A formula line goes in brackets. Other lines that used it keep its value.
    /// </summary>
    public static (bool Moved, string Message) Move(SheetSession s, int srcId, int dstId, bool snapshot = true)
    {
        var src = s.Sheet.Find(srcId); var dst = s.Sheet.Find(dstId);
        if (src == null || dst == null || srcId == dstId) return (false, "Drop a line onto a different line.");
        if (SheetMath.DependsOn(s.Sheet, srcId, dstId))
            return (false, $"{Name(src)} is built on {Name(dst)}, so it can't go inside it.");

        if (snapshot) s.Snapshot();

        var inner = src.Tokens.Select(t => t.Clone()).ToList();
        while (inner.Count > 0 && inner[^1].Kind is TokKind.Op or TokKind.LParen) inner.RemoveAt(inner.Count - 1);
        int open = inner.Count(t => t.Kind == TokKind.LParen) - inner.Count(t => t.Kind == TokKind.RParen);
        for (int i = 0; i < open; i++) inner.Add(Token.RP());

        if (inner.Count > 0)
        {
            bool simple = inner.Count == 1;
            if (simple && !string.IsNullOrEmpty(src.Label)) inner[0].Note = src.Label;
            List<Token> Piece() => simple
                ? new List<Token> { inner[0].Clone() }
                : new[] { Token.LP() }.Concat(inner.Select(t => t.Clone())).Append(Token.RP()).ToList();

            bool linked = false;
            for (int i = dst.Tokens.Count - 1; i >= 0; i--)
            {
                if (dst.Tokens[i].Kind == TokKind.Ref && dst.Tokens[i].Id == srcId)
                {
                    dst.Tokens.RemoveAt(i);
                    dst.Tokens.InsertRange(i, Piece());
                    linked = true;
                }
            }
            if (!linked)
            {
                if (dst.LastToken is { IsValueEnd: true }) dst.Tokens.Add(Token.Op("+"));
                dst.Tokens.AddRange(Piece());
            }
        }

        string msg = $"Moved {Name(src)} into {Name(dst)}.";
        s.RemoveLine(srcId);
        s.Edit = null;
        s.Current = dstId;
        return (true, msg);
    }

    static string Name(Line l) => string.IsNullOrEmpty(l.Label) ? "this line" : l.Label;
}
