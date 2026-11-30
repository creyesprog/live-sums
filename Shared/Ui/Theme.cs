using System.Windows;
using System.Windows.Media;

namespace LiveSums.Shared.Ui;

/// <summary>
/// Colour brushes (Paper, Ink, Thread, …) used through DynamicResource.
/// Graph-paper palette: ink-blue numbers, amber threads linking results to where they're used.
/// </summary>
public static class Theme
{
    public static bool IsDark { get; private set; }

    public static readonly IReadOnlyDictionary<string, string> Light = new Dictionary<string, string>
    {
        ["Paper"] = "#EEF1F6", ["GridLine"] = "#DFE5EF", ["Ink"] = "#1B2A4E", ["InkSoft"] = "#5D6A88",
        ["Thread"] = "#D2702A", ["ThreadSoft"] = "#24D2702A", ["Panel"] = "#FFFFFF", ["KeyBg"] = "#F2F4F8",
        ["KeyOp"] = "#E1E7F2", ["KeyEq"] = "#1B2A4E", ["KeyEqFg"] = "#FFFFFF", ["LineBrush"] = "#CFD6E4",
        ["Sel"] = "#2F5BD3", ["SelSoft"] = "#1A2F5BD3", ["Danger"] = "#C2412D",
    };

    public static readonly IReadOnlyDictionary<string, string> Dark = new Dictionary<string, string>
    {
        ["Paper"] = "#11161F", ["GridLine"] = "#1A2130", ["Ink"] = "#E3E8F4", ["InkSoft"] = "#8E99B4",
        ["Thread"] = "#F09A4C", ["ThreadSoft"] = "#29F09A4C", ["Panel"] = "#171D29", ["KeyBg"] = "#202838",
        ["KeyOp"] = "#2A3447", ["KeyEq"] = "#F09A4C", ["KeyEqFg"] = "#11161F", ["LineBrush"] = "#2A3344",
        ["Sel"] = "#86A6FF", ["SelSoft"] = "#1F86A6FF", ["Danger"] = "#FF7C66",
    };

    public static void Apply(ResourceDictionary resources, bool dark)
    {
        IsDark = dark;
        foreach (var (key, hex) in dark ? Dark : Light)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            resources[key] = brush;
        }
    }
}
