using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Features.TypeExpression.Model;
using LiveSums.Shared.Config;
using LiveSums.Widgets.Keypad.Model;
using LiveSums.Widgets.Keypad.Ui;
using LiveSums.Widgets.Readout.Model;
using LiveSums.Widgets.SheetCanvas.Model;
using LiveSums.Widgets.Toast.Ui;
using Xunit;
using static LiveSums.Tests.S;

namespace LiveSums.Tests;

public class SheetCanvasTests
{
    static Sheet Blank(params Line[] lines) { var s = MakeSheet(lines); s.Example = false; return s; }

    public class Positive
    {
        [Fact]
        public void Example_draws_every_line_and_thread() => Ui.Thread.Run(w =>
        {
            Assert.Equal(6, w.Paper.CardEls.Count);
            Assert.Equal(6, w.Paper.LinkPaths.Count);
            Assert.Equal("5,616", Ui.Text((Button)w.Paper.ResultEls[6]));
        });

        [Fact]
        public void Clicking_a_result_links_it_and_draws_a_thread() => Ui.Thread.Run(w =>
        {
            w.Press("2"); w.Press("×");
            Ui.Click((Button)w.Paper.ResultEls[1]);
            Assert.Single(w.Paper.RefEls);
            Assert.Single(w.Paper.LinkPaths);
        }, Blank(L(1, "Rate", N("48"))));

        [Fact]
        public void Selecting_a_line_shows_label_box_and_tools() => Ui.Thread.Run(w =>
        {
            w.Paper.CardEls[1].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
            Ui.Pump();
            var card = w.Paper.CardEls[1];
            Ui.Find<TextBox>(card).Single().Text = "Scrolls";
            Assert.Equal("Scrolls", w.Session.Sheet.Find(1)!.Label);
            Assert.Equal("Scrolls", SheetStore.Load()!.Find(1)!.Label);   // saved straight away
            Assert.NotNull(Ui.ButtonIn(card, "Copy result"));
            Assert.NotNull(Ui.ButtonIn(card, "Delete line"));
        }, Blank(L(1, N("420000"))));

        [Fact]
        public void Delete_button_then_undo_from_the_message() => Ui.Thread.Run(w =>
        {
            SelectLine.Select(w.Session, 1); w.Refresh();
            Ui.Click(Ui.ButtonIn(w.Paper.CardEls[1], "Delete line"));
            Assert.Single(w.Paper.CardEls);
            Assert.Contains("deleted", w.Toast.Text.Text);
            Assert.Equal("6", Ui.Text((Button)w.Paper.ResultEls[2]));
            Ui.Click(w.Toast.Action);
            Assert.Equal(2, w.Paper.CardEls.Count);
        }, Blank(L(1, N("6")), L(2, R(1), O("×"), N("1"))));

        [Fact]
        public void LineAt_finds_the_line_under_a_point() => Ui.Thread.Run(w =>
        {
            var arc = w.Paper.CardEls[1];
            Assert.Equal(1, w.Paper.LineAt(new Point(Canvas.GetLeft(arc) + 10, Canvas.GetTop(arc) + 10), except: 2));
        }, Blank(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000"))));

        [Fact]
        public void Moved_number_shows_its_label_on_hover() => Ui.Thread.Run(w =>
        {
            LiveSums.Features.MoveIntoFormula.Model.MoveIntoFormula.Move(w.Session, 2, 1); w.Refresh();
            Assert.Empty(w.Paper.LinkPaths);
            var moved = Ui.Find<Button>(w.Paper.CardEls[1]).First(b => Ui.Text(b) == "420,000");
            Assert.Contains("Scrolls", moved.ToolTip as string);
        }, Blank(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000"))));

        [Fact]
        public void Second_line_is_drawn_below_without_overlap() => Ui.Thread.Run(w =>
        {
            foreach (var k in new[] { "1", "5", "0", "eq", "4", "2", "0", "eq" }) w.Press(k);
            var lines = w.Session.Sheet.Lines;
            Assert.True(lines[1].Y >= lines[0].Y + w.Paper.CardEls[lines[0].Id].ActualHeight);
        }, Blank());
    }

    public class Negative
    {
        [Fact]
        public void Errors_are_shown_as_error() => Ui.Thread.Run(w =>
            Assert.Equal("Error", Ui.Text((Button)w.Paper.ResultEls[1])), Blank(L(1, N("1"), O("÷"), N("0"))));

        [Fact]
        public void LineAt_ignores_the_dragged_line_and_empty_paper() => Ui.Thread.Run(w =>
        {
            var arc = w.Paper.CardEls[1];
            var inside = new Point(Canvas.GetLeft(arc) + 10, Canvas.GetTop(arc) + 10);
            Assert.Null(w.Paper.LineAt(inside, except: 1));
            Assert.Null(w.Paper.LineAt(new Point(5000, 5000), except: 2));
        }, Blank(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000"))));

        [Fact]
        public void Empty_sheet_draws_no_lines_or_threads() => Ui.Thread.Run(w =>
        {
            Assert.Empty(w.Paper.CardEls);
            Assert.Empty(w.Paper.LinkPaths);
        }, Blank());

        [Fact]
        public void Copy_on_an_empty_line_explains_there_is_nothing_to_copy() => Ui.Thread.Run(w =>
        {
            SelectLine.Select(w.Session, 1); w.Refresh();
            // Calls the model directly: the real button would touch your clipboard.
            Assert.Equal("Nothing to copy yet.", LiveSums.Features.CopyResult.Model.CopyResult.Copy(w.Session, 1, _ => { }));
        }, Blank(L(1)));
    }
}
