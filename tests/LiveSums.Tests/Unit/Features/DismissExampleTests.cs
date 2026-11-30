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

public class DismissExampleTests
{
    public class Positive
    {
        [Fact]
        public void Keeps_the_lines_and_hides_the_notice()
        {
            var s = new LiveSums.Entities.Worksheet.Model.SheetSession(SheetModel.CreateExample());
            Assert.True(DismissExample.Keep(s));
            Assert.False(s.Sheet.Example);
            Assert.Equal(6, s.Sheet.Lines.Count);
        }
    }

    public class Negative
    {
        [Fact] public void Not_an_example_is_refused() => Assert.False(DismissExample.Keep(Session(L(1, N("1")))));
    }
}
