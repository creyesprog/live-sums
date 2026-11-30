using LiveSums.Features.ClearSheet.Model;
using LiveSums.Features.CopyResult.Model;
using LiveSums.Features.DeleteLine.Model;
using LiveSums.Features.DismissExample.Model;
using LiveSums.Features.LabelLine.Model;
using LiveSums.Features.MoveLine.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using LiveSums.Features.Undo.Model;
using Xunit;
using LiveSums.Tests.Support;
using static LiveSums.Tests.Support.S;
using SheetModel = LiveSums.Entities.Worksheet.Model.Sheet;

namespace LiveSums.Tests.Unit;

public class LabelLineTests
{
    public class Positive
    {
        [Fact] public void Sets_the_label() { var s = Session(L(1, N("6"))); Assert.True(LabelLine.Set(s, 1, "Scrolls")); Assert.Equal("Scrolls", s.Sheet.Find(1)!.Label); }
        [Fact] public void Label_can_be_cleared() { var s = Session(L(1, "Old", N("6"))); LabelLine.Set(s, 1, ""); Assert.Equal("", s.Sheet.Find(1)!.Label); }
    }

    public class Negative
    {
        [Fact] public void Capped_at_60_characters() { var s = Session(L(1, N("6"))); LabelLine.Set(s, 1, new string('x', 80)); Assert.Equal(60, s.Sheet.Find(1)!.Label.Length); }
        [Fact] public void Null_becomes_empty() { var s = Session(L(1, "Old", N("6"))); LabelLine.Set(s, 1, null); Assert.Equal("", s.Sheet.Find(1)!.Label); }
        [Fact] public void Missing_line_is_refused() => Assert.False(LabelLine.Set(Session(), 1, "x"));
    }
}
