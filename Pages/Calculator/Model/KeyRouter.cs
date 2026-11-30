using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.EditNumber.Model;
using LiveSums.Features.TypeExpression.Model;

namespace LiveSums.Pages.Calculator.Model;

/// <summary>
/// Sends a keypad or keyboard key to the right feature: to the number being changed if there is one,
/// otherwise to the end of the current line. An operator while changing a number continues the line.
/// </summary>
public static class KeyRouter
{
    public static void Press(SheetSession s, string key)
    {
        if (EditNumber.TryPress(s, key)) return;
        TypeExpression.Press(s, key);
    }
}
