using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace LiveSums.Shared.Lib;

/// <summary>Reads and follows the Windows light/dark setting.</summary>
public static class WindowsTheme
{
    public static bool AppsUseDarkMode()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Gives the window a dark title bar (Windows 10 20H1 and later).</summary>
    public static void UseDarkTitleBar(Window window)
    {
        try { int on = 1; DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref on, sizeof(int)); }
        catch { /* older Windows: keep the default title bar */ }
    }
}
