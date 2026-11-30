using LiveSums.Entities.Worksheet.Model;

namespace LiveSums.Features.DismissExample.Model;

/// <summary>"Keep it": keeps the example sheet's lines and hides the example notice.</summary>
public static class DismissExample
{
    /// <summary>False when the sheet isn't the example.</summary>
    public static bool Keep(SheetSession s)
    {
        if (!s.Sheet.Example) return false;
        s.Sheet.Example = false;
        return true;
    }
}
