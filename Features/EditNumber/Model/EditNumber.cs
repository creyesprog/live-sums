using LiveSums.Entities.Worksheet.Model;
using LiveSums.Shared.Config;

namespace LiveSums.Features.EditNumber.Model;

/// <summary>Changing a number already on the paper; every line built on it updates.</summary>
public static class EditNumber
{
    /// <summary>Starts changing number <paramref name="ti"/> of line <paramref name="id"/>. False when that isn't a number.</summary>
    public static bool Start(SheetSession s, int id, int ti)
    {
        if (s.Sheet.Find(id)?.Tokens.ElementAtOrDefault(ti) is not { Kind: TokKind.Num }) return false;
        if (s.Current != id) s.CommitCurrent();
        s.Snapshot();   // the whole change undoes in one step
        s.Current = id; s.Edit = new EditState { Id = id, Ti = ti, Fresh = true }; s.InsertAt = null;
        return true;
    }

    /// <summary>The number being changed, if any.</summary>
    public static Token? Target(SheetSession s) =>
        s.Edit is { } e && s.Sheet.Find(e.Id)?.Tokens.ElementAtOrDefault(e.Ti) is { Kind: TokKind.Num } t ? t : null;

    /// <summary>
    /// Sends a key to the number being changed. Returns true when the key was used.
    /// The first digit replaces the number; = finishes. Any other key ends the change and returns false,
    /// so the caller can type it at the end of the line instead.
    /// </summary>
    public static bool TryPress(SheetSession s, string key)
    {
        if (s.Edit == null) return false;
        var k = Target(s);
        if (k == null) { s.Edit = null; return false; }

        if (CalcKeys.IsDigit(key))
        {
            if (s.Edit.Fresh) { k.V = key == CalcKeys.Point ? "0." : key; s.Edit.Fresh = false; }
            else k.AppendDigit(key);
            return true;
        }
        switch (key)
        {
            case CalcKeys.Back:
                k.V = k.V.Length > 1 ? k.V[..^1] : "0";
                if (k.V == "-") k.V = "0";
                s.Edit.Fresh = false;
                return true;
            case CalcKeys.Negate:
                k.V = k.V.StartsWith('-') ? k.V[1..] : "-" + k.V;
                return true;
            case CalcKeys.Clear:
                k.V = "0"; s.Edit.Fresh = false;
                return true;
            case CalcKeys.Eq:
                s.CommitCurrent();
                return true;
            default:
                s.Edit = null;
                return false;
        }
    }
}
