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
        SheetStore.MigrateLegacy();   // bring over the sheet saved before the rename from Threadline
        new CalculatorWindow().Show();
    }
}
