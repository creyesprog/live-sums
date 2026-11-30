using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Pages.Calculator.Ui;
using LiveSums.Shared.Ui;

namespace LiveSums.Tests;

/// <summary>
/// One WPF UI thread for all window tests (WPF allows a single Application per process).
/// Windows open off-screen and are driven through code, never through the real mouse or keyboard,
/// so nothing can reach other windows on your desktop.
/// </summary>
sealed class Ui
{
    static readonly Lazy<Ui> instance = new(() => new Ui());
    public static Ui Thread => instance.Value;

    Dispatcher dispatcher = null!;

    Ui()
    {
        using var ready = new ManualResetEventSlim();
        var t = new System.Threading.Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.InitializeComponent();
            Theme.Apply(app.Resources, dark: false);
            ready.Set();
            Dispatcher.Run();
        });
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
        ready.Wait();
    }

    /// <summary>Runs code on the UI thread.</summary>
    public void Invoke(Action a)
    {
        Exception? failure = null;
        dispatcher.Invoke(() => { try { a(); } catch (Exception ex) { failure = ex; } });
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Opens the calculator off-screen with <paramref name="start"/> saved (null = first run), runs the test, closes it.</summary>
    public void Run(Action<CalculatorWindow> test, Sheet? start = null) => Invoke(() =>
    {
        if (start == null) File.Delete(SheetStore.FilePath); else SheetStore.Save(start);
        var w = new CalculatorWindow
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000, Top = -32000, ShowActivated = false, ShowInTaskbar = false,
        };
        try { w.Show(); Pump(); test(w); }
        finally { w.Close(); }
    });

    /// <summary>Lets queued layout and Loaded work finish.</summary>
    public static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    public static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); Pump(); }

    public static IEnumerable<T> Find<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T t) yield return t;
            foreach (var d in Find<T>(child)) yield return d;
        }
    }

    public static string Text(Button b) => b.Content switch { TextBlock tb => tb.Text, string s => s, _ => "" };

    public static Button ButtonIn(DependencyObject root, string text) => Find<Button>(root).First(b => Text(b) == text);
}
