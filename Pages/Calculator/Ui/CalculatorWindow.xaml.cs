using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.ClearSheet.Model;
using LiveSums.Features.DismissExample.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.Undo.Model;
using LiveSums.Pages.Calculator.Model;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;
using LiveSums.Widgets.Keypad.Model;
using LiveSums.Widgets.Keypad.Ui;
using LiveSums.Widgets.Readout.Ui;
using LiveSums.Widgets.SheetCanvas.Ui;
using LiveSums.Widgets.Toast.Ui;

namespace LiveSums.Pages.Calculator.Ui;

/// <summary>The calculator page: puts the widgets together, routes keys, and saves after every change.</summary>
public partial class CalculatorWindow : Window
{
    internal readonly SheetSession Session;
    internal readonly SheetCanvasView Paper;
    internal readonly KeypadView Keypad = new();
    internal readonly ReadoutView Readout = new();
    internal readonly ToastView Toast = new();

    readonly DispatcherTimer clearTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly bool canSave = true;
    bool clearArmed;

    public CalculatorWindow() : this(SheetStore.Load()) { }

    CalculatorWindow(LoadResult saved) : this(new SheetSession(saved.Sheet ?? Sheet.CreateExample()))
    {
        canSave = saved.CanSave;
        if (SheetNotice.For(saved) is not string text) return;
        NoticeText.Text = text;
        NoticeOkBtn.Visibility = canSave ? Visibility.Visible : Visibility.Collapsed;   // "not saved" stays up
        Notice.Visibility = Visibility.Visible;
    }

    public CalculatorWindow(SheetSession session)
    {
        InitializeComponent();
        Session = session;
        Paper = new SheetCanvasView(session);
        PaperHost.Children.Add(Paper);
        PaperHost.Children.Add(Toast);
        KeypadHost.Content = Keypad;
        ReadoutHost.Content = Readout;

        Paper.Changed += Refresh;
        Paper.Edited += () => { Save(); UndoBtn.IsEnabled = Session.CanUndo; Readout.Update(Session); };
        Paper.Message += (msg, offerUndo) => ShowMessage(msg, offerUndo);
        Keypad.KeyPressed += Press;

        clearTimer.Tick += (_, _) => DisarmClear();
        Loaded += (_, _) => Refresh();
        PreviewKeyDown += (_, e) => e.Handled = HandleKey(e.Key, Keyboard.Modifiers);
        PreviewTextInput += (_, e) => e.Handled = HandleText(e.Text);
        SourceInitialized += (_, _) => { if (Theme.IsDark) WindowsTheme.UseDarkTitleBar(this); };
    }

    /// <summary>Redraws every widget from the session and saves.</summary>
    internal void Refresh()
    {
        Paper.Render();
        Readout.Update(Session);
        UndoBtn.IsEnabled = Session.CanUndo;
        Banner.Visibility = Session.Sheet.Example ? Visibility.Visible : Visibility.Collapsed;
        Save();
        if (IsActive && Keyboard.FocusedElement is not TextBox { IsVisible: true }) Focus();
    }

    /// <summary>Saves, unless that would destroy a sheet that couldn't be opened.</summary>
    void Save() { if (canSave) SheetStore.Save(Session.Sheet); }

    internal void Press(string key) { KeyRouter.Press(Session, key); Refresh(); }

    internal void Undo() { if (UndoHistory.Undo(Session)) Refresh(); }

    void ShowMessage(string msg, bool offerUndo) => Toast.Show(msg, offerUndo ? "Undo" : null, offerUndo ? Undo : null);

    // ---------------------------------------------------------------- keyboard
    /// <summary>Non-character keys. Returns true when handled.</summary>
    internal bool HandleKey(Key key, ModifierKeys mods)
    {
        if (Keyboard.FocusedElement is TextBox)
        {
            if (key is Key.Enter or Key.Escape) { Focus(); return true; }
            return false;
        }
        if (key == Key.Z && mods == ModifierKeys.Control) { Undo(); return true; }
        if (mods is not (ModifierKeys.None or ModifierKeys.Shift)) return false;
        if (key == Key.Escape) { SelectLine.Escape(Session); Refresh(); return true; }
        if (KeyMap.ForKey(key) is not string k) return false;
        Press(k);
        return true;
    }

    /// <summary>Typed characters. Returns true when handled.</summary>
    internal bool HandleText(string text)
    {
        if (Keyboard.FocusedElement is TextBox || string.IsNullOrEmpty(text)) return false;
        if (KeyMap.ForChar(text[0]) is not string key) return false;
        Press(key);
        return true;
    }

    // ---------------------------------------------------------------- header and banner
    void Undo_Click(object sender, RoutedEventArgs e) => Undo();

    /// <summary>First click arms the button for 3 seconds; the second click clears.</summary>
    internal void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (!clearArmed)
        {
            clearArmed = true;
            ClearBtn.Content = "Click again to clear";
            ClearBtn.SetResourceReference(ForegroundProperty, "Danger");
            ClearBtn.SetResourceReference(BorderBrushProperty, "Danger");
            clearTimer.Start();
            return;
        }
        DisarmClear();
        if (ClearSheet.Clear(Session)) { Refresh(); ShowMessage(ClearSheet.Done, offerUndo: true); }
    }

    void DisarmClear()
    {
        clearTimer.Stop(); clearArmed = false;
        ClearBtn.Content = "Clear sheet";
        ClearBtn.ClearValue(ForegroundProperty); ClearBtn.ClearValue(BorderBrushProperty);
    }

    void NoticeOk_Click(object sender, RoutedEventArgs e) => Notice.Visibility = Visibility.Collapsed;
    void StartBlank_Click(object sender, RoutedEventArgs e) { if (ClearSheet.Clear(Session)) Refresh(); }
    void KeepExample_Click(object sender, RoutedEventArgs e) { if (DismissExample.Keep(Session)) Refresh(); }
}
