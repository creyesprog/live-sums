using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveSums.Entities.Worksheet.Api;
using LiveSums.Tests.Support;
using LiveSums.Widgets.Readout.Model;
using Xunit;
using static LiveSums.Tests.Support.S;

namespace LiveSums.Tests.Integration;

/// <summary>
/// How the calculator window wires its parts together: loading and saving, keyboard and keypad routing,
/// and keeping the readout, Undo button and example notice in step. User journeys are in the behavioral tests.
/// </summary>
public class CalculatorWindowTests
{
    public class Positive
    {
        [Fact]
        public void With_no_save_file_it_opens_the_example_with_its_notice() => Ui.Thread.Run(w =>
        {
            Assert.True(w.Session.Sheet.Example);
            Assert.Equal(6, w.Paper.CardEls.Count);
            Assert.Equal(Visibility.Visible, w.Banner.Visibility);
        });

        [Fact]
        public void A_saved_sheet_is_loaded_and_drawn() => Ui.Thread.Run(w =>
        {
            Assert.Equal(2, w.Paper.CardEls.Count);
            Assert.Equal("570,000", Ui.Text((Button)w.Paper.ResultEls[1]));
            Assert.Equal(Visibility.Collapsed, w.Banner.Visibility);
        }, Blank(ArcStaffLines()));

        [Fact]
        public void Every_change_is_saved_to_disk() => Ui.Thread.Run(w =>
        {
            foreach (var k in new[] { "4", "2", "eq" }) Ui.Click(w.Keypad.Button(k));
            Assert.Equal("42", SheetStore.Load().Sheet!.Lines.Single().Text());
        }, Blank());

        [Fact]
        public void Keypad_buttons_reach_the_sheet_and_the_readout() => Ui.Thread.Run(w =>
        {
            foreach (var k in new[] { "1", "2", "+", "3" }) Ui.Click(w.Keypad.Button(k));
            Assert.Equal("12 + 3", w.Session.CurrentLine!.Text());
            Assert.Equal("15", w.Readout.Big.Text);
        }, Blank());

        [Fact]
        public void Typed_characters_are_routed_like_keypad_keys() => Ui.Thread.Run(w =>
        {
            foreach (var ch in "6*7") Assert.True(w.HandleText(ch.ToString()));
            Assert.True(w.HandleKey(Key.Enter, ModifierKeys.None));
            Assert.Equal(42, w.Session.Value(w.Session.Sheet.Lines[0].Id));
        }, Blank());

        [Fact]
        public void Backspace_delete_escape_and_ctrl_z_are_routed() => Ui.Thread.Run(w =>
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
        public void Undo_button_is_enabled_only_when_there_is_history() => Ui.Thread.Run(w =>
        {
            Assert.False(w.UndoBtn.IsEnabled);
            Ui.Click(w.Keypad.Button("1"));
            Assert.True(w.UndoBtn.IsEnabled);
            Ui.Click(w.UndoBtn);
            Assert.False(w.UndoBtn.IsEnabled);
        }, Blank());

        [Fact]
        public void Readout_follows_the_selection() => Ui.Thread.Run(w =>
        {
            Assert.Equal(ReadoutText.StartHint, w.Readout.What.Text);
            Ui.Click((Button)w.Paper.ResultEls[2]);   // Scrolls, a lone number: starts changing it
            Assert.Equal(ReadoutText.Changing, w.Readout.What.Text);
        }, Blank(ArcStaffLines()));
    }

    public class Negative
    {
        [Fact]
        public void Keys_the_calculator_ignores_are_not_handled() => Ui.Thread.Run(w =>
        {
            Assert.False(w.HandleText("a"));
            Assert.False(w.HandleText(""));
            Assert.False(w.HandleKey(Key.A, ModifierKeys.Control));
            Assert.False(w.HandleKey(Key.Enter, ModifierKeys.Alt));
            Assert.False(w.HandleKey(Key.Tab, ModifierKeys.None));
            Assert.Empty(w.Session.Sheet.Lines);
        }, Blank());

        [Fact]
        public void A_corrupt_save_file_falls_back_to_the_example() => Ui.Thread.Invoke(() =>
        {
            Directory.CreateDirectory(SheetStore.DataDir);
            File.WriteAllText(SheetStore.FilePath, "{ broken");
            var w = Ui.Open();
            try { Assert.True(w.Session.Sheet.Example); }
            finally { w.Close(); }
        });

        [Fact]
        public void Undo_with_no_history_changes_nothing() => Ui.Thread.Run(w =>
        {
            Ui.Click(w.UndoBtn);
            Assert.Single(w.Session.Sheet.Lines);
        }, Blank(L(1, N("5"))));

        [Fact]
        public void Typing_into_a_label_is_not_taken_as_a_calculation() => Ui.Thread.Run(w =>
        {
            w.Paper.CardEls[1].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
            Ui.Pump();
            var box = Ui.Find<TextBox>(w.Paper.CardEls[1]).Single();
            Keyboard.Focus(box);
            Assert.Same(box, Keyboard.FocusedElement);
            Assert.False(w.HandleText("7"));
            Assert.Equal("5 + 0", w.Session.Text(1));
        }, Blank(L(1, N("5"), O("+"), N("0"))));
    }
}
