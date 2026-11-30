using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using LiveSums.Entities.Worksheet.Lib;
using LiveSums.Entities.Worksheet.Model;
using LiveSums.Features.CopyResult.Model;
using LiveSums.Features.DeleteLine.Model;
using LiveSums.Features.LabelLine.Model;
using LiveSums.Features.LinkResult.Model;
using LiveSums.Features.MoveIntoFormula.Model;
using LiveSums.Features.MoveLine.Model;
using LiveSums.Features.SelectLine.Model;
using LiveSums.Shared.Lib;
using LiveSums.Shared.Ui;
using LiveSums.Widgets.SheetCanvas.Model;
using WPath = System.Windows.Shapes.Path;
using WRect = System.Windows.Shapes.Rectangle;
using WEllipse = System.Windows.Shapes.Ellipse;

namespace LiveSums.Widgets.SheetCanvas.Ui;

/// <summary>The graph paper: draws every line, the threads between results and where they're used, and handles clicks and drags.</summary>
public sealed class SheetCanvasView : UserControl
{
    static readonly FontFamily Mono = new("Cascadia Mono, Consolas");

    readonly SheetSession session;
    internal readonly ScrollViewer Scroller;
    internal readonly Canvas Board;

    // Built on every render; used for drawing threads, placing lines and by the tests.
    internal readonly Dictionary<int, FrameworkElement> ResultEls = new();
    internal readonly List<(FrameworkElement Tok, int RefId, int LineId)> RefEls = new();
    internal readonly Dictionary<int, Border> CardEls = new();
    internal readonly List<WPath> LinkPaths = new();
    readonly List<UIElement> linkEls = new();

    /// <summary>The sheet changed: redraw everything.</summary>
    public event Action? Changed;
    /// <summary>A label is being typed: save, but don't redraw (that would interrupt typing).</summary>
    public event Action? Edited;
    /// <summary>A message for the user; true offers Undo.</summary>
    public event Action<string, bool>? Message;

    public SheetCanvasView(SheetSession session)
    {
        this.session = session;
        session.PlaceNext = PlaceBelowLowest;
        Board = new Canvas();
        Board.MouseLeftButtonDown += (_, e) =>
        {
            var p = e.GetPosition(Board);
            SelectLine.ClickPaper(session, p.X, p.Y);
            Changed?.Invoke();
        };
        Scroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Focusable = false,
            Content = Board,
        };
        Scroller.SizeChanged += (_, _) => { SizeBoard(); DrawLinks(); };
        Scroller.ScrollChanged += (_, e) => { if (e.ViewportWidthChange != 0 || e.ViewportHeightChange != 0) SizeBoard(); };
        Content = Scroller;
        Loaded += (_, _) => Board.Background ??= MakeGridBrush();
    }

    Brush B(string key) => (Brush)FindResource(key);
    Sheet Sheet => session.Sheet;

    void Do(Func<string?> action, bool offerUndo = false)
    {
        var msg = action();
        Changed?.Invoke();
        if (msg != null) Message?.Invoke(msg, offerUndo);
    }

    /// <summary>Puts a new line below the lowest drawn line, using real drawn heights.</summary>
    (double X, double Y) PlaceBelowLowest()
    {
        if (Sheet.Lines.Count == 0) return (24, 24);
        double bottom = 0;
        foreach (var line in Sheet.Lines)
        {
            double h = CardEls.TryGetValue(line.Id, out var el) && el.ActualHeight > 0 ? el.ActualHeight : 60;
            bottom = Math.Max(bottom, line.Y + h);
        }
        return (24, Math.Ceiling((bottom + 28) / 24) * 24);
    }

    // ---------------------------------------------------------------- rendering
    public void Render()
    {
        Board.Background ??= MakeGridBrush();
        var get = SheetMath.Evaluator(Sheet);
        Board.Children.Clear();
        ResultEls.Clear(); RefEls.Clear(); CardEls.Clear(); linkEls.Clear(); LinkPaths.Clear();

        if (Sheet.Lines.Count == 0 && session.InsertAt == null)
        {
            var empty = new TextBlock { MaxWidth = 440, TextWrapping = TextWrapping.Wrap, Foreground = B("InkSoft"), FontSize = 14, LineHeight = 22 };
            empty.Inlines.Add(new System.Windows.Documents.Run("Type a number to start a line.") { FontWeight = FontWeights.SemiBold, Foreground = B("Ink") });
            empty.Inlines.Add(new System.Windows.Documents.LineBreak());
            empty.Inlines.Add(new System.Windows.Documents.Run("Click any result to carry it into a new line. Click any number later to change it, and every line built on it updates. Click empty paper to choose where the next line goes."));
            Canvas.SetLeft(empty, 24); Canvas.SetTop(empty, 24);
            Board.Children.Add(empty);
        }

        foreach (var line in Sheet.Lines)
        {
            var card = BuildCard(line, get);
            CardEls[line.Id] = card;
            Board.Children.Add(card);
        }

        if (session.InsertAt is { } ip)
        {
            var ghost = new StackPanel { Orientation = Orientation.Horizontal, IsHitTestVisible = false };
            ghost.Children.Add(MakeCaret(24));
            ghost.Children.Add(new TextBlock { Text = "next line here", Foreground = B("Sel"), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            Canvas.SetLeft(ghost, ip.X); Canvas.SetTop(ghost, ip.Y);
            Board.Children.Add(ghost);
        }

        Board.UpdateLayout();
        SizeBoard();
        DrawLinks();
        if (session.Current is int cid && CardEls.TryGetValue(cid, out var curEl)) curEl.BringIntoView();
    }

    Border BuildCard(Line c, Func<int, double?> get)
    {
        bool isCur = session.Current == c.Id;
        bool pickable = LinkResult.CanPick(session, c.Id);
        var edit = session.Edit;

        var card = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(2, 6, 10, 6),
            BorderBrush = isCur ? B("Sel") : Brushes.Transparent,
            Background = isCur ? B("Panel") : Brushes.Transparent,
            MaxWidth = 620,
        };
        if (isCur) card.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = Theme.IsDark ? 0.5 : 0.16 };
        Canvas.SetLeft(card, c.X); Canvas.SetTop(card, c.Y);
        Panel.SetZIndex(card, isCur ? 2 : 1);

        var row = new DockPanel();
        card.Child = row;
        var grip = MakeGrip(c, card, isCur);
        DockPanel.SetDock(grip, Dock.Left);
        row.Children.Add(grip);
        card.MouseEnter += (_, _) => grip.Visibility = Visibility.Visible;
        card.MouseLeave += (_, _) => { if (!isCur && !grip.IsMouseCaptured) grip.Visibility = Visibility.Hidden; };

        var body = new StackPanel();
        row.Children.Add(body);

        if (isCur) body.Children.Add(MakeLabelBox(c));
        else if (!string.IsNullOrEmpty(c.Label))
            body.Children.Add(new TextBlock { Text = c.Label.ToUpperInvariant(), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = B("InkSoft"), Margin = new Thickness(2, 0, 0, 1) });

        var ex = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        body.Children.Add(ex);
        bool single = c.IsSingleNumber;

        for (int ti = 0; ti < c.Tokens.Count; ti++)
        {
            var k = c.Tokens[ti];
            int index = ti;
            switch (k.Kind)
            {
                case TokKind.Num:
                {
                    bool editing = edit != null && edit.Id == c.Id && edit.Ti == ti;
                    var b = TokenButton(Fmt.Typed(k.V), 21, FontWeights.Medium);
                    b.Padding = new Thickness(3, 0, 3, 0);
                    if (editing) { b.Background = B("Sel"); b.Foreground = B("Panel"); }
                    else if (single && pickable) b.Background = B("ThreadSoft");
                    b.ToolTip = single && pickable ? "Use this number in the current line"
                              : k.Note != null ? $"{k.Note} · click to change" : "Change this number";
                    b.Click += (_, _) => Do(() => CanvasActions.TapNumber(session, c.Id, index));
                    if (single) ResultEls[c.Id] = b;
                    ex.Children.Add(b);
                    break;
                }
                case TokKind.Ref:
                {
                    var v = get(k.Id);
                    var b = TokenButton(v == null ? "…" : Fmt.Value(v), 18, FontWeights.Medium);
                    b.Padding = new Thickness(9, 0, 9, 0);
                    b.Margin = new Thickness(2, 2, 2, 2);
                    b.Tag = new CornerRadius(12);
                    b.BorderBrush = B("Thread"); b.BorderThickness = new Thickness(1.5); b.Background = B("ThreadSoft");
                    if (Fmt.IsError(v)) b.Foreground = B("Danger");
                    var src = Sheet.Find(k.Id);
                    b.ToolTip = string.IsNullOrEmpty(src?.Label) ? "Linked result" : $"Linked: {src!.Label}";
                    b.Click += (_, _) => Do(() => { SelectLine.Select(session, c.Id); return null; });
                    RefEls.Add((b, k.Id, c.Id));
                    ex.Children.Add(b);
                    break;
                }
                default:
                {
                    string s = k.Kind switch { TokKind.Op => k.V, TokKind.LParen => "(", TokKind.RParen => ")", _ => "%" };
                    ex.Children.Add(new TextBlock { Text = s, FontFamily = Mono, FontSize = 21, Foreground = B("InkSoft"), Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
                    break;
                }
            }
        }

        if (isCur && edit == null) ex.Children.Add(MakeCaret(24));

        if (!single && c.Tokens.Count > 0)
        {
            var v = get(c.Id);
            ex.Children.Add(new TextBlock { Text = "=", FontFamily = Mono, FontSize = 21, Foreground = B("InkSoft"), Margin = new Thickness(8, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            var r = TokenButton(v == null ? "…" : Fmt.Value(v), 21, FontWeights.SemiBold);
            r.Padding = new Thickness(3, 0, 3, 0);
            r.BorderBrush = B("Thread"); r.BorderThickness = new Thickness(0, 0, 0, 2);
            r.Tag = new CornerRadius(3, 3, 0, 0);
            if (pickable) r.Background = B("ThreadSoft");
            if (Fmt.IsError(v)) r.Foreground = B("Danger");
            r.ToolTip = "Click to use this result in another line";
            r.Click += (_, _) => Do(() => LinkResult.Tap(session, c.Id));
            ResultEls[c.Id] = r;
            ex.Children.Add(r);
        }

        if (isCur)
        {
            var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            var copy = SmallButton("Copy result", B("InkSoft"));
            copy.Click += (_, _) => Message?.Invoke(CopyResult.Copy(session, c.Id, Clipboard.SetText), false);
            var del = SmallButton("Delete line", B("Danger"));
            del.Margin = new Thickness(6, 0, 0, 0);
            del.Click += (_, _) => Do(() => DeleteLine.Delete(session, c.Id) ? DeleteLine.Done : null, offerUndo: true);
            tools.Children.Add(copy); tools.Children.Add(del);
            body.Children.Add(tools);
        }

        card.MouseLeftButtonDown += (_, e) => { e.Handled = true; Do(() => { SelectLine.Select(session, c.Id); return null; }); };
        return card;
    }

    FrameworkElement MakeLabelBox(Line c)
    {
        var tb = new TextBox
        {
            Text = c.Label, MaxLength = Line.MaxLabelLength, Width = 240, HorizontalAlignment = HorizontalAlignment.Left,
            Background = Brushes.Transparent, Foreground = B("Ink"), BorderBrush = B("LineBrush"), BorderThickness = new Thickness(0, 0, 0, 1),
            FontSize = 11.5, FontWeight = FontWeights.SemiBold, Padding = new Thickness(0, 1, 0, 1), CaretBrush = B("Sel"),
        };
        var placeholder = new TextBlock { Text = "ADD A LABEL", FontSize = 11.5, Foreground = B("InkSoft"), Opacity = 0.7, IsHitTestVisible = false, Margin = new Thickness(2, 1, 0, 0) };
        placeholder.Visibility = string.IsNullOrEmpty(c.Label) ? Visibility.Visible : Visibility.Collapsed;
        bool snapped = false;
        tb.GotKeyboardFocus += (_, _) => { if (!snapped) { session.Snapshot(); snapped = true; Edited?.Invoke(); } };
        tb.TextChanged += (_, _) =>
        {
            LabelLine.Set(session, c.Id, tb.Text);
            placeholder.Visibility = tb.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            Edited?.Invoke();
        };
        var g = new Grid();
        g.Children.Add(tb); g.Children.Add(placeholder);
        return g;
    }

    Button TokenButton(string text, double size, FontWeight weight) => new()
    {
        Style = (Style)FindResource("FlatBase"),
        Content = new TextBlock { Text = text, FontFamily = Mono, FontSize = size, FontWeight = weight },
        VerticalAlignment = VerticalAlignment.Center,
    };

    Button SmallButton(string text, Brush fg) => new()
    {
        Style = (Style)FindResource("FlatBase"),
        Content = text, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = fg,
        BorderBrush = B("LineBrush"), BorderThickness = new Thickness(1), Padding = new Thickness(8, 3, 8, 3),
        Tag = new CornerRadius(6),
    };

    FrameworkElement MakeCaret(double height)
    {
        var caret = new WRect { Width = 2, Height = height, Fill = B("Sel"), Margin = new Thickness(3, 0, 3, 0), VerticalAlignment = VerticalAlignment.Center };
        if (SystemParameters.ClientAreaAnimation)
            caret.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.55)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        return caret;
    }

    // ---------------------------------------------------------------- dragging (MoveLine + MoveIntoFormula)
    FrameworkElement MakeGrip(Line c, Border card, bool isCur)
    {
        var dots = new Canvas { Width = 10, Height = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (x, y) in new[] { (0, 0), (6, 0), (0, 6), (6, 6), (0, 12), (6, 12) })
        {
            var e = new WEllipse { Width = 3.2, Height = 3.2, Fill = B("InkSoft") };
            Canvas.SetLeft(e, x); Canvas.SetTop(e, y);
            dots.Children.Add(e);
        }
        var grip = new Border
        {
            Width = 20, Height = 30, Margin = new Thickness(0, 4, 2, 0), Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top, Cursor = Cursors.SizeAll, Child = dots,
            Visibility = isCur ? Visibility.Visible : Visibility.Hidden, ToolTip = "Drag to move, or drop onto another line",
        };

        Point start = default; double ox = 0, oy = 0; bool moved = false;
        int? dropId = null;
        Brush? dropBorder = null, dropBg = null;

        void ClearDrop()
        {
            if (dropId is int d && CardEls.TryGetValue(d, out var t)) { t.BorderBrush = dropBorder; t.Background = dropBg; }
            dropId = null;
        }

        grip.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            start = e.GetPosition(Board); ox = c.X; oy = c.Y; moved = false; dropId = null;
            grip.CaptureMouse();
        };
        grip.MouseMove += (_, e) =>
        {
            if (!grip.IsMouseCaptured) return;
            var p = e.GetPosition(Board);
            double dx = p.X - start.X, dy = p.Y - start.Y;
            if (!moved && Math.Abs(dx) + Math.Abs(dy) < 3) return;
            if (!moved) { MoveLine.Start(session); moved = true; }
            MoveLine.To(session, c.Id, ox + dx, oy + dy);
            Canvas.SetLeft(card, c.X); Canvas.SetTop(card, c.Y);

            // Over another line? Dropping there puts this line inside its formula.
            int? over = LineAt(p, c.Id);
            if (over != dropId)
            {
                ClearDrop();
                if (over is int o && MoveIntoFormula.CanDrop(session, c.Id, o) && CardEls.TryGetValue(o, out var target))
                {
                    dropId = o; dropBorder = target.BorderBrush; dropBg = target.Background;
                    target.BorderBrush = B("Thread"); target.Background = B("ThreadSoft");
                }
            }
            card.Opacity = dropId != null ? 0.6 : 1;
            DrawLinks();
        };
        grip.MouseLeftButtonUp += (_, e) =>
        {
            if (!grip.IsMouseCaptured) return;
            grip.ReleaseMouseCapture();
            e.Handled = true;
            if (moved) FinishDrag(c.Id, ox, oy, dropId);
            else Do(() => { SelectLine.Select(session, c.Id); return null; });
        };
        return grip;
    }

    /// <summary>Letting go of a dragged line: into another line's formula when over one, otherwise where it was dropped.</summary>
    void FinishDrag(int id, double origX, double origY, int? target) =>
        Do(() => CanvasActions.Drop(session, id, origX, origY, target), offerUndo: target != null);

    /// <summary>
    /// The whole drag-and-drop of line <paramref name="id"/> onto line <paramref name="target"/>, as the mouse does it.
    /// Tests use this: they can't move the real mouse.
    /// </summary>
    internal void DragOnto(int id, int target)
    {
        if (Sheet.Find(id) is not Line l || Sheet.Find(target) is not Line t) return;
        double ox = l.X, oy = l.Y;
        MoveLine.Start(session);
        MoveLine.To(session, id, t.X + 10, t.Y + 10);
        FinishDrag(id, ox, oy, MoveIntoFormula.CanDrop(session, id, target) ? target : null);
    }

    /// <summary>The line drawn under board point <paramref name="p"/>, ignoring line <paramref name="except"/>.</summary>
    internal int? LineAt(Point p, int except)
    {
        foreach (var (id, el) in CardEls)
        {
            if (id == except) continue;
            var r = new Rect(Canvas.GetLeft(el), Canvas.GetTop(el), el.ActualWidth, el.ActualHeight);
            if (r.Contains(p)) return id;
        }
        return null;
    }

    void SizeBoard()
    {
        double w = 0, h = 0;
        foreach (var el in CardEls.Values)
        {
            w = Math.Max(w, Canvas.GetLeft(el) + el.ActualWidth);
            h = Math.Max(h, Canvas.GetTop(el) + el.ActualHeight);
        }
        Board.Width = Math.Max(Scroller.ViewportWidth, w + 160);
        Board.Height = Math.Max(Scroller.ViewportHeight, h + 160);
    }

    /// <summary>Draws a thread from each result to every place it is used.</summary>
    void DrawLinks()
    {
        foreach (var el in linkEls) Board.Children.Remove(el);
        linkEls.Clear(); LinkPaths.Clear();
        Board.UpdateLayout();

        foreach (var (tok, refId, lineId) in RefEls)
        {
            if (!ResultEls.TryGetValue(refId, out var src) || !src.IsVisible || !tok.IsVisible) continue;
            Rect a = Bounds(src), z = Bounds(tok);
            Point p0, p1, c1, c2;
            bool below = z.Top >= a.Bottom - 2, above = z.Bottom <= a.Top + 2;
            if (below || above)
            {
                double ax = a.Left + a.Width / 2, zx = z.Left + z.Width / 2;
                double ay = below ? a.Bottom : a.Top, zy = below ? z.Top : z.Bottom;
                double dy = Math.Max(24, Math.Abs(zy - ay) / 2) * (below ? 1 : -1);
                p0 = new(ax, ay); p1 = new(zx, zy); c1 = new(ax, ay + dy); c2 = new(zx, zy - dy);
            }
            else
            {
                bool right = z.Left >= a.Right;
                double ax = right ? a.Right : a.Left, zx = right ? z.Left : z.Right;
                double ay = a.Top + a.Height / 2, zy = z.Top + z.Height / 2;
                double dx = Math.Max(24, Math.Abs(zx - ax) / 2) * (right ? 1 : -1);
                p0 = new(ax, ay); p1 = new(zx, zy); c1 = new(ax + dx, ay); c2 = new(zx - dx, zy);
            }
            bool hot = session.Current is int cu && (cu == lineId || cu == refId);
            var fig = new PathFigure { StartPoint = p0 };
            fig.Segments.Add(new BezierSegment(c1, c2, p1, true));
            var path = new WPath
            {
                Data = new PathGeometry(new[] { fig }), Stroke = B("Thread"),
                StrokeThickness = hot ? 2.2 : 1.6, Opacity = hot ? 1 : 0.55, IsHitTestVisible = false,
            };
            Panel.SetZIndex(path, 0);
            Board.Children.Add(path); linkEls.Add(path); LinkPaths.Add(path);
            foreach (var pt in new[] { p0, p1 })
            {
                var dot = new WEllipse { Width = 6, Height = 6, Fill = B("Thread"), IsHitTestVisible = false };
                Canvas.SetLeft(dot, pt.X - 3); Canvas.SetTop(dot, pt.Y - 3);
                Panel.SetZIndex(dot, 0);
                Board.Children.Add(dot); linkEls.Add(dot);
            }
        }
    }

    Rect Bounds(FrameworkElement el) =>
        el.TransformToAncestor(Board).TransformBounds(new Rect(0, 0, el.ActualWidth, el.ActualHeight));

    Brush MakeGridBrush()
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(B("Paper"), null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
        group.Children.Add(new GeometryDrawing(null, new Pen(B("GridLine"), 1), Geometry.Parse("M0,0.5 L24,0.5 M0.5,0 L0.5,24")));
        return new DrawingBrush(group)
        {
            TileMode = TileMode.Tile, Stretch = Stretch.None,
            Viewport = new Rect(0, 0, 24, 24), ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 24, 24), ViewboxUnits = BrushMappingMode.Absolute,
        };
    }
}
