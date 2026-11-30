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

public class CopyResultTests
{
    public class Positive
    {
        [Fact]
        public void Copies_a_plain_number()
        {
            string? copied = null;
            var msg = CopyResult.Copy(ArcStaff(), 1, t => copied = t);
            Assert.Equal("570000", copied);
            Assert.Equal("Copied 570,000", msg);
        }

        [Fact] public void TextFor_a_lone_number() => Assert.Equal("420000", CopyResult.TextFor(ArcStaff(), 2));
    }

    public class Negative
    {
        [Fact] public void Empty_line_has_nothing_to_copy() => Assert.Equal(CopyResult.NothingToCopy, CopyResult.Copy(Session(L(1)), 1, _ => Assert.Fail("should not copy")));
        [Fact] public void Error_has_nothing_to_copy() => Assert.Null(CopyResult.TextFor(Session(L(1, N("1"), O("÷"), N("0"))), 1));
        [Fact] public void Missing_line_has_nothing_to_copy() => Assert.Null(CopyResult.TextFor(Session(), 4));
        [Fact] public void Busy_clipboard_is_reported() => Assert.Equal(CopyResult.ClipboardBusy, CopyResult.Copy(ArcStaff(), 1, _ => throw new InvalidOperationException()));
    }
}
