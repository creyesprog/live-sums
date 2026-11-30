using System.IO;
using System.Runtime.CompilerServices;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Pages.Calculator.Model;
using Xunit;

// Several tests share SheetStore.DataDir and one WPF thread, so run them one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace LiveSums.Tests;

static class TestSetup
{
    public static readonly string DataDir = Path.Combine(Path.GetTempPath(), "LiveSums.Tests", Guid.NewGuid().ToString("N"));

    /// <summary>Runs before any test: points saving at a throwaway folder so tests never touch your real sheet.</summary>
    [ModuleInitializer]
    internal static void Init()
    {
        SheetStore.DataDir = DataDir;
        SheetStore.LegacyDataDir = null;   // never read the real pre-rename sheet either
    }
}

/// <summary>Small builders used across tests.</summary>
static class S
{
    public static Token N(string v) => Token.Num(v);
    public static Token O(string v) => Token.Op(v);
    public static Token R(int id) => Token.Ref(id);

    public static Line L(int id, params Token[] t) => new() { Id = id, X = 24, Y = 24 + (id - 1) * 96, Tokens = t.ToList() };
    public static Line L(int id, string label, params Token[] t) { var l = L(id, t); l.Label = label; return l; }

    public static Sheet MakeSheet(params Line[] lines) => new() { NextId = lines.Length == 0 ? 1 : lines.Max(l => l.Id) + 1, Lines = lines.ToList() };

    public static SheetSession Session(params Line[] lines) => new(MakeSheet(lines));

    /// <summary>Your Arc Staff / Scrolls example: Arc Staff = 150000 + [Scrolls]; Scrolls = 420000.</summary>
    public static SheetSession ArcStaff() => Session(
        L(1, "Arc Staff", N("150000"), O("+"), R(2)),
        L(2, "Scrolls", N("420000")));

    /// <summary>Presses keys through the page's key routing, like the keypad does.</summary>
    public static SheetSession Keys(this SheetSession s, params string[] keys) { foreach (var k in keys) KeyRouter.Press(s, k); return s; }

    /// <summary>Renders a line as text, e.g. "150000 + [2]".</summary>
    public static string Text(this Line l) => string.Join(" ", l.Tokens.Select(t => t.Kind switch
    {
        TokKind.Num => t.V, TokKind.Op => t.V, TokKind.Ref => $"[{t.Id}]",
        TokKind.LParen => "(", TokKind.RParen => ")", _ => "%",
    }));

    public static string Text(this SheetSession s, int id) => s.Sheet.Find(id)!.Text();
}
