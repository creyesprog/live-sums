using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.LabelLine.Model;

/// <summary>Naming a line, e.g. "Scrolls".</summary>
public static class LabelLine
{
    /// <summary>Sets the label, cut to 60 characters. False when the line doesn't exist.</summary>
    public static bool Set(SheetSession s, int id, string? label)
    {
        if (s.Sheet.Find(id) is not Line l) return false;
        label ??= "";
        l.Label = label.Length > Line.MaxLabelLength ? label[..Line.MaxLabelLength] : label;
        return true;
    }
}
