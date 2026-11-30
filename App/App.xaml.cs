using System.Windows;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Pages.Calculator.Ui;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;

namespace LiveSums;

/// <summary>App layer: applies the theme and opens the calculator page.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Theme.Apply(Resources, WindowsTheme.AppsUseDarkMode());
        PrepareSaveFolder();
        new CalculatorWindow().Show();
    }

    /// <summary>Runs before the first window opens: brings over the sheet saved before the rename from Threadline.</summary>
    internal static bool PrepareSaveFolder() => SheetStore.MigrateLegacy();
}
