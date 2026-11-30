using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.EditNumber.Model;
using LiveSums.Pages.Calculator.Model;
using LiveSums.Widgets.Readout.Model;
using Xunit;
using static LiveSums.Tests.S;

namespace LiveSums.Tests;

public class CalculatorPageTests
{
    static Sheet Blank(params Line[] lines) { var s = MakeSheet(lines); s.Example = false; return s; }

    public class Positive
    {
        [Fact]
        public void First_run_shows_the_example_and_its_notice() => Ui.Thread.Run(w =>
        {
            Assert.Equal(6, w.Session.Sheet.Lines.Count);
            Assert.Equal(Visibility.Visible, w.Banner.Visibility);
        });

        [Fact]
        public void Saved_sheet_is_loaded_on_start() => Ui.Thread.Run(w =>
        {
            Assert.Equal(570000, w.Session.Value(1));
            Assert.Equal(Visibility.Collapsed, w.Banner.Visibility);
        }, Blank(L(1, "Arc Staff", N("150000"), O("+"), R(2)), L(2, "Scrolls", N("420000"))));

        [Fact]
        public void Keypad_types_and_the_readout_follows() => Ui.Thread.Run(w =>
        {
            foreach (var k in new[] { "1", "2", "+", "3" }) Ui.Click(w.Keypad.Button(k));
            Assert.Equal("15", w.Readout.Big.Text);
        }, Blank());

        [Fact]
        public void Keyboard_types() => Ui.Thread.Run(w =>
        {
            foreach (var ch in "6*7") Assert.True(w.HandleText(ch.ToString()));
            Assert.True(w.HandleKey(Key.Enter, ModifierKeys.None));
            Assert.Equal(42, w.Session.Value(w.Session.Sheet.Lines[0].Id));
        }, Blank());

        [Fact]
        public void Keyboard_backspace_delete_escape_and_undo() => Ui.Thread.Run(w =>
        {
            foreach (var ch in "123") w.HandleText(ch.ToString());
            Assert.True(w.HandleKey(Key.Back, ModifierKeys.None));
            Assert.Equal("12", w.Session.CurrentLine!.Text());
            Assert.True(w.HandleKey(Key.Delete, ModifierKeys.None));
            Assert.Equal("", w.Session.CurrentLine!.Text());
            w.HandleText("5");
            Assert.True(w.HandleKey(Key.Escape, ModifierKeys.None));
            Assert.Null(w.Session.Current);
            Assert.True(w.HandleKey(Key.Z, ModifierKeys.Control));
        }, Blank());

        [Fact]
        public void Changing_a_number_updates_the_screen() => Ui.Thread.Run(w =>
        {
            Ui.Click((Button)w.Paper.ResultEls[1]);   // 48
            foreach (var k in new[] { "5", "0" }) Ui.Click(w.Keypad.Button(k));
            Assert.Equal(ReadoutText.Changing, w.Readout.What.Text);
            Ui.Click(w.Keypad.Button("eq"));
            Assert.Equal("5,850", Ui.Text((Button)w.Paper.ResultEls[6]));
        });

        [Fact]
        public void Undo_button_follows_history() => Ui.Thread.Run(w =>
        {
            Assert.False(w.UndoBtn.IsEnabled);
            w.Press("1");
            Assert.True(w.UndoBtn.IsEnabled);
            Ui.Click(w.UndoBtn);
            Assert.Empty(w.Session.Sheet.Lines);
            Assert.False(w.UndoBtn.IsEnabled);
        }, Blank());

        [Fact]
        public void Clear_sheet_on_second_click() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.ClearBtn);
            Assert.Equal("Click again to clear", w.ClearBtn.Content);
            Ui.Click(w.ClearBtn);
            Assert.Empty(w.Session.Sheet.Lines);
            Assert.Equal("Sheet cleared.", w.Toast.Text.Text);
        });

        [Fact]
        public void Keep_it_hides_the_notice() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.KeepExampleBtn);
            Assert.Equal(Visibility.Collapsed, w.Banner.Visibility);
            Assert.Equal(6, w.Session.Sheet.Lines.Count);
        });

        [Fact]
        public void Start_blank_empties_the_sheet() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.StartBlankBtn);
            Assert.Empty(w.Session.Sheet.Lines);
            Assert.Equal(ReadoutText.EmptyHint, w.Readout.What.Text);
        });

        [Fact]
        public void Every_change_is_saved() => Ui.Thread.Run(w =>
        {
            foreach (var k in new[] { "4", "2", "eq" }) w.Press(k);
            Assert.Equal("42", SheetStore.Load()!.Lines.Single().Text());
        }, Blank());
    }

    public class Negative
    {
        [Fact]
        public void Ignored_keys_are_not_handled() => Ui.Thread.Run(w =>
        {
            Assert.False(w.HandleText("a"));
            Assert.False(w.HandleText(""));
            Assert.False(w.HandleKey(Key.A, ModifierKeys.Control));
            Assert.False(w.HandleKey(Key.Enter, ModifierKeys.Alt));
            Assert.Empty(w.Session.Sheet.Lines);
        }, Blank());

        [Fact]
        public void Clear_sheet_needs_two_clicks() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.ClearBtn);
            Assert.Equal(6, w.Session.Sheet.Lines.Count);
        });

        [Fact]
        public void Undo_with_no_history_changes_nothing() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.UndoBtn);
            Assert.Single(w.Session.Sheet.Lines);
        }, Blank(L(1, N("5"))));

        [Fact]
        public void Corrupt_save_file_falls_back_to_the_example() => Ui.Thread.Invoke(() =>
        {
            System.IO.Directory.CreateDirectory(SheetStore.DataDir);
            System.IO.File.WriteAllText(SheetStore.FilePath, "{ broken");
            var w = new LiveSums.Pages.Calculator.Ui.CalculatorWindow();
            Assert.True(w.Session.Sheet.Example);
            w.Close();
        });
    }
}
