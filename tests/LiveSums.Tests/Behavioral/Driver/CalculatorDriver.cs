using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Pages.Calculator.Ui;
using LiveSums.Tests.Support;
using LiveSums.Widgets.Keypad.Model;

namespace LiveSums.Tests.Behavioral;

/// <summary>
/// Drives the real calculator window the way a person uses it, and reads back what is on screen.
/// Lines are named by their label. Scenarios use only this class, so they read like the user's steps.
/// Nothing here sends real mouse or keyboard input: buttons are pressed through code on an off-screen window.
/// </summary>
public sealed class CalculatorDriver
{
    readonly CalculatorWindow w;
    CalculatorDriver(CalculatorWindow w) => this.w = w;

    // ---------------------------------------------------------------- Given
    /// <summary>Opens the app with <paramref name="saved"/> as the saved sheet (null: first launch, no save file).</summary>
    public static void Run(Action<CalculatorDriver> scenario, Sheet? saved = null) =>
        Ui.Thread.Run(w => scenario(new CalculatorDriver(w)), saved);

    /// <summary>Opens the app exactly as a real launch does, including preparing the save folder.</summary>
    public static void Launch(Action<CalculatorDriver> scenario) => Ui.Thread.Invoke(() =>
    {
        App.PrepareSaveFolder();
        var w = Ui.Open();
        try { scenario(new CalculatorDriver(w)); }
        finally { w.Close(); }
    });

    // ---------------------------------------------------------------- When: keypad and keyboard
    /// <summary>Clicks keypad buttons for each character, e.g. "12+3=" or "6*7=".</summary>
    public CalculatorDriver Type(string keys)
    {
        foreach (char ch in keys)
            Ui.Click(w.Keypad.Button(KeyMap.ForChar(ch) ?? throw new ArgumentException($"No keypad key for '{ch}'")));
        return this;
    }

    /// <summary>Clicks one keypad key by its name, e.g. "back", "neg", "clear", "%".</summary>
    public CalculatorDriver Press(string key) { Ui.Click(w.Keypad.Button(key)); return this; }

    /// <summary>Types on the physical keyboard (characters the calculator understands are used, others ignored).</summary>
    public CalculatorDriver TypeOnKeyboard(string text) { foreach (char ch in text) w.HandleText(ch.ToString()); Ui.Pump(); return this; }

    public CalculatorDriver PressEscape() { w.HandleKey(Key.Escape, ModifierKeys.None); Ui.Pump(); return this; }
    public CalculatorDriver PressCtrlZ() { w.HandleKey(Key.Z, ModifierKeys.Control); Ui.Pump(); return this; }

    // ---------------------------------------------------------------- When: the paper
    /// <summary>Clicks a line's result (for a line that is just a number, the number itself).</summary>
    public CalculatorDriver ClickResultOf(string line) { Ui.Click((Button)w.Paper.ResultEls[Id(line)]); return this; }

    /// <summary>Clicks a number shown inside a line, e.g. ClickNumber("22", in: "Income tax at 22%").</summary>
    public CalculatorDriver ClickNumber(string shown, string @in)
    {
        Ui.Click(Ui.Find<Button>(w.Paper.CardEls[Id(@in)]).First(b => Ui.Text(b) == shown));
        return this;
    }

    /// <summary>Clicks a line to work on it.</summary>
    public CalculatorDriver SelectLine(string line)
    {
        w.Paper.CardEls[Id(line)].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
        Ui.Pump();
        return this;
    }

    /// <summary>Types a label into the line being worked on.</summary>
    public CalculatorDriver Label(string text)
    {
        Ui.Find<TextBox>(CurrentCard()).Single().Text = text;
        Ui.Pump();
        return this;
    }

    /// <summary>Drags one line by its dots and drops it onto another.</summary>
    public CalculatorDriver DragLineOnto(string line, string onto) { w.Paper.DragOnto(Id(line), Id(onto)); Ui.Pump(); return this; }

    public CalculatorDriver ClickDeleteLine() { Ui.Click(Ui.ButtonIn(CurrentCard(), "Delete line")); return this; }

    // ---------------------------------------------------------------- When: header, notice and messages
    public CalculatorDriver ClickUndo() { Ui.Click(w.UndoBtn); return this; }
    public CalculatorDriver ClickClearSheet() { Ui.Click(w.ClearBtn); return this; }
    public CalculatorDriver ClickKeepIt() { Ui.Click(w.KeepExampleBtn); return this; }
    public CalculatorDriver ClickStartBlank() { Ui.Click(w.StartBlankBtn); return this; }
    public CalculatorDriver ClickUndoInMessage() { Ui.Click(w.Toast.Action); return this; }
    public CalculatorDriver DismissNotice() { Ui.Click(w.NoticeOkBtn); return this; }

    // ---------------------------------------------------------------- Then
    /// <summary>The result shown for a line, e.g. "570,000".</summary>
    public string ResultOf(string line) => Ui.Text((Button)w.Paper.ResultEls[Id(line)]);

    /// <summary>The result shown for the n-th line from the top-left (1-based), for unlabelled lines.</summary>
    public string ResultOfLine(int n) => Ui.Text((Button)w.Paper.ResultEls[Ordered()[n - 1].Id]);

    /// <summary>Everything a line shows, e.g. "150,000 + 420,000 = 570,000".</summary>
    public string Shows(string line) => ShowsCard(w.Paper.CardEls[Id(line)]);

    /// <summary>Everything the n-th line shows (1-based, top to bottom).</summary>
    public string ShowsLine(int n) => ShowsCard(w.Paper.CardEls[Ordered()[n - 1].Id]);

    public int LineCount => w.Paper.CardEls.Count;
    public int ThreadCount => w.Paper.LinkPaths.Count;
    public IReadOnlyList<string> Labels => Ordered().Select(l => l.Label).ToList();
    public string Readout => w.Readout.Big.Text;
    public string ReadoutHint => w.Readout.What.Text;
    public string Message => w.Toast.Visibility == Visibility.Visible ? w.Toast.Text.Text : "";
    public bool MessageOffersUndo => w.Toast.Visibility == Visibility.Visible && w.Toast.Action.Visibility == Visibility.Visible;
    public bool ExampleNoticeShown => w.Banner.Visibility == Visibility.Visible;
    /// <summary>The notice shown when the saved sheet could not be opened, or "".</summary>
    public string SheetNotice => w.Notice.Visibility == Visibility.Visible ? w.NoticeText.Text : "";
    public bool NoticeCanBeDismissed => w.NoticeOkBtn.Visibility == Visibility.Visible;
    public string ClearButtonText => (string)w.ClearBtn.Content;
    public bool UndoAvailable => w.UndoBtn.IsEnabled;

    /// <summary>True when the second line sits fully below the first, without overlapping.</summary>
    public bool IsBelow(int lower, int upper)
    {
        var lines = Ordered();
        var up = w.Paper.CardEls[lines[upper - 1].Id];
        return lines[lower - 1].Y >= lines[upper - 1].Y + up.ActualHeight;
    }

    // ---------------------------------------------------------------- helpers
    int Id(string label) =>
        w.Session.Sheet.Lines.SingleOrDefault(l => l.Label == label)?.Id
        ?? throw new InvalidOperationException($"No line labelled \"{label}\". Lines: {string.Join(", ", Labels)}");

    List<Line> Ordered() => w.Session.Sheet.Lines.OrderBy(l => l.Y).ThenBy(l => l.X).ToList();

    Border CurrentCard() =>
        w.Session.Current is int id ? w.Paper.CardEls[id] : throw new InvalidOperationException("No line is selected.");

    static string ShowsCard(Border card)
    {
        var expr = Ui.Find<WrapPanel>(card).First();
        var parts = new List<string>();
        foreach (var child in expr.Children)
        {
            if (child is Button b) parts.Add(Ui.Text(b));
            else if (child is TextBlock t) parts.Add(t.Text);
        }
        return string.Join(" ", parts);
    }
}
