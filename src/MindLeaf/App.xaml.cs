using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.UI.Input;
using Windows.Foundation;
using Windows.System;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.Core;
using Path = System.IO.Path;
using Shape = Microsoft.UI.Xaml.Shapes.Path;
using Button = Microsoft.UI.Xaml.Controls.Button;
using V = Microsoft.UI.Xaml.VerticalAlignment;
using A = Microsoft.UI.Xaml.HorizontalAlignment;
namespace MindLeaf;

public partial class App : Application
{
    Window? window;
    public App() { InitializeComponent(); }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new Editor(); window.Activate();
    }
}

class Editor : Window
{

    const string Navy = "23324B", Muted = "627289", Teal = "087E76";
    static readonly SolidColorBrush primary = Brush(Navy), secondary = Brush(Muted), accentInk = Brush(Teal), panel = Brush("FFFFFF"), edge = Brush("E2E9ED");
    static SolidColorBrush Brush(string s) => new(Color.FromArgb(255, Convert.ToByte(s.Substring(0, 2), 16), Convert.ToByte(s.Substring(2, 2), 16), Convert.ToByte(s.Substring(4, 2), 16)));
    static SolidColorBrush Ink(string code) => code switch { Navy => primary, Muted => secondary, Teal => accentInk, _ => Brush(code) };
    static readonly (string name, string bg, string hub, string branches)[] schemes ={
        ("极简白","FCFDFE","22354C","4388D8 15A08A F08B55 916CDF D96091 C1A146"),
        ("晨雾","F2F6F9","405570","658DBA 4A9F9C C58E72 977FB9 BD7590 9F9D59"),
        ("森林","F2F8F3","194B40","268C74 76A248 D28742 4996AE A97A69 849453"),
        ("海洋","F0F8FC","153C60","347FCC 21A497 5873C3 46A6CB 8270C2 409F72"),
        ("奶油","FFFAF0","594038","DA7B52 6C9B77 C29B36 A583C1 CD6780 6093B3"),
        ("暮色","F6F4FC","3B345F","7669D3 D2759E 618DCC 8F74B2 449F9B C68B52")};
    string[] colors = schemes[0].branches.Split(' ');
    string[] pale = { "E1EFFF", "D8F5ED", "FFE9DB", "F0E6FF", "FCE1EC", "F8F2CE" };
    string hub = schemes[0].hub, canvasColor = schemes[0].bg;
    int themeIndex, appearance;
    bool dark, styling;
    static string Mix(string a, string b, double t)
    {
        string result = ""; for (int i = 0; i < 6; i += 2) result += ((int)Math.Round(Convert.ToByte(a.Substring(i, 2), 16) * (1 - t) + Convert.ToByte(b.Substring(i, 2), 16) * t)).ToString("X2");
        return result;
    }
    void Style(bool remember = false)
    {
        if (styling) return; styling = true;
        try
        {
            shell.RequestedTheme = appearance == 1 ? ElementTheme.Light : appearance == 2 ? ElementTheme.Dark : ElementTheme.Default;
            dark = shell.ActualTheme == ElementTheme.Dark;
            var scheme = schemes[themeIndex]; hub = dark ? Mix(scheme.hub, "596B8D", .38) : scheme.hub;
            canvasColor = dark ? Mix(scheme.hub, "0F141D", .78) : scheme.bg;
            colors = scheme.branches.Split(' ').Select(c => dark ? Mix(c, "FFFFFF", .28) : c).ToArray();
            pale = colors.Select(c => Mix(canvasColor, c, dark ? .25 : .17)).ToArray();
            primary.Color = Brush(dark ? "EEF3FC" : Navy).Color;
            secondary.Color = Brush(dark ? "B2C1D6" : Muted).Color;
            accentInk.Color = Brush(dark ? "65DACE" : Teal).Color;
            panel.Color = Brush(dark ? "252E40" : "FFFFFF").Color;
            edge.Color = Brush(dark ? "3B4658" : "E2E9ED").Color;
            view.Background = Brush(canvasColor); outline.Background = panel; findBar.Background = panel;
            AppWindow.TitleBar.ButtonForegroundColor = primary.Color; AppWindow.TitleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            if (remember) try { Directory.CreateDirectory(home); Atomic(Path.Combine(home, "appearance.txt"), $"{themeIndex} {appearance}"); } catch { }
            if (ready) Draw();
        }
        finally { styling = false; }
    }
    void SetupStyle(Button button)
    {
        try { var a = File.ReadAllText(Path.Combine(home, "appearance.txt")).Split(' '); themeIndex = Math.Clamp(int.Parse(a[0]), 0, 5); appearance = Math.Clamp(int.Parse(a[1]), 0, 2); } catch { }
        var menu = new MenuFlyout(); button.Flyout = menu;
        var styles = new List<MenuFlyoutItem>(); var modes = new List<MenuFlyoutItem>();
        for (int j = 0; j < 6; j++)
        {
            int i = j; var option = new MenuFlyoutItem { Icon = new FontIcon { Glyph = "\uE91F", Foreground = Brush(schemes[j].branches[..6]) } };
            styles.Add(option); option.Click += (_, _) => { Commit(); themeIndex = i; Style(true); }; menu.Items.Add(option);
        }
        menu.Items.Add(new MenuFlyoutSeparator()); string[] names = { "跟随系统", "浅色", "深色" };
        for (int j = 0; j < 3; j++)
        {
            int i = j; var option = new MenuFlyoutItem(); modes.Add(option);
            option.Click += (_, _) => { Commit(); appearance = i; Style(true); }; menu.Items.Add(option);
        }
        menu.Opening += (_, _) =>
        {
            for (int i = 0; i < 6; i++) styles[i].Text = schemes[i].name + (themeIndex == i ? "   ✓" : "");
            for (int i = 0; i < 3; i++) modes[i].Text = names[i] + (appearance == i ? "   ✓" : "");
        };
        shell.ActualThemeChanged += (_, _) => { if (!styling) Style(); }; Style();
    }
    static TextBlock Label(string s, double size = 14, string color = Navy, bool bold = false) => new() { Text = s, FontFamily = new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI"), FontSize = size, Foreground = Ink(color), VerticalAlignment = V.Center, FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal };
    static StackPanel Row(double gap = 4) => new() { Orientation = Orientation.Horizontal, Spacing = gap, VerticalAlignment = V.Center };
    static Button Btn(string glyph, string name, Action run, string caption = "", bool accent = false)
    {
        var r = Row(7);
        if (glyph != "") r.Children.Add(new FontIcon { Glyph = glyph, FontSize = 15, Foreground = Ink(accent ? "FFFFFF" : Navy) });
        if (caption != "") r.Children.Add(Label(caption, 14, accent ? "FFFFFF" : Navy, true));
        var b = new Button { Content = r, Height = 36, MinWidth = 36, Padding = new Thickness(caption == "" ? 8 : 13, 0, caption == "" ? 8 : 13, 0), CornerRadius = new CornerRadius(9), Background = accent ? Ink(Teal) : new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), IsTabStop = false };
        b.Click += (_, _) => run(); ToolTipService.SetToolTip(b, name); Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(b, name); return b;
    }
    readonly Grid shell = new(), view = new() { Background = Ink("F7F9FC") };
    readonly Canvas paper = new() { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), IsTabStop = true };
    readonly StackPanel list = new() { Spacing = 3 };
    readonly ScrollViewer outline = new() { Width = 236, Background = Ink("FFFFFF"), Visibility = Visibility.Collapsed };
    readonly TextBlock title = Label("", 14, Navy, true), status = Label("", 12, Muted), percent = Label("", 13), mode = Label("", 13, Teal, true);
    readonly List<Topic> all = new();
    Topic root = Topic.Demo(), sel;
    Topic? focus;
    string? file;
    string saved = "";
    readonly List<Snapshot> undo = new(), redo = new();
    double zoom = 1, dx, dy;
    bool ready, closing, busy;
    TextBox? edit;
    Button back = null!, forward = null!;
    public Editor()
    {
        sel = root; saved = root.Encode(); Title = "MindLeaf";
        var area = Microsoft.UI.Windowing.DisplayArea.Primary.WorkArea;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(Math.Min(area.Width - 32, 1420), Math.Min(area.Height - 40, 940)));

        Content = shell;
        try { SystemBackdrop = new MicaBackdrop(); } catch { shell.Background = panel; }
        ExtendsContentIntoTitleBar = true;
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "MindLeaf.ico"));
        shell.RowDefinitions.Add(new() { Height = new GridLength(54) }); shell.RowDefinitions.Add(new());
        var head = new Grid { Padding = new Thickness(13, 0, 146, 0), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = edge };
        head.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); head.ColumnDefinitions.Add(new()); head.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        shell.Children.Add(head);
        var left = Row(2); head.Children.Add(left);
        var logo = new Grid { Width = 32, Height = 32, Margin = new Thickness(0, 0, 5, 0) };
        logo.Children.Add(new Image { Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "MindLeaf.png"))) }); left.Children.Add(logo);
        var brand = Label("MindLeaf", 16, Navy, true);
        brand.Margin = new Thickness(0, 0, 12, 0);
        brand.FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");
        left.Children.Add(brand);
        var menu = Btn("\uE8B7", "文件", () => { });
        var popup = new MenuFlyout();
        void Item(string s, Action a) { var i = new MenuFlyoutItem { Text = s }; i.Click += (_, _) => a(); popup.Items.Add(i); }
        Item("新建导图    Ctrl+N", () => _ = Load(true)); Item("打开…    Ctrl+O", () => _ = Load(false));
        Item("保存    Ctrl+S", () => _ = Save(false)); Item("另存为…    Ctrl+Shift+S", () => _ = Save(true));
        Item("导出 SVG 图片…", () => _ = Save(true, true)); FilesMenu(popup); menu.Flyout = popup;
        timer.Tick += (_, _) => FlushDraft();
        Closed += (_, _) => { closing = true; ClearDraft(); };
        shell.Loaded += (_, _) =>
        {
            if (Recoverable().Length > 0) status.Text = "有本地草稿 · 文件 › 恢复草稿";
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length == 2 && args[1].EndsWith(".leaf", StringComparison.OrdinalIgnoreCase))
            {
                DispatcherQueue.TryEnqueue(() => { _ = Load(false, args[1]); });
            }
        };
        left.Children.Add(menu); left.Children.Add(Btn("\uE74E", "保存  Ctrl+S", () => _ = Save(false)));
        left.Children.Add(Btn("\uE8FD", "切换大纲", ToggleList));
        title.TextTrimming = TextTrimming.CharacterEllipsis; title.Margin = new Thickness(12, 0, 8, 0); title.IsHitTestVisible = false;
        var grip = new Grid { Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        grip.Children.Add(title); Grid.SetColumn(grip, 1); head.Children.Add(grip); SetTitleBar(grip);
        var right = Row(2); Grid.SetColumn(right, 2); head.Children.Add(right);
        right.Children.Add(back = Btn("\uE7A7", "撤销  Ctrl+Z", () => History(undo, redo)));
        right.Children.Add(forward = Btn("\uE7A6", "重做  Ctrl+Y", () => History(redo, undo)));
        right.Children.Add(Btn("\uE721", "搜索  Ctrl+F", OpenFind));
        right.Children.Add(Btn("\uE9D9", "聚焦分支  Ctrl+Shift+F", FocusBranch));
        var style = Btn("\uE790", "主题和外观", () => { }); right.Children.Add(style); SetupStyle(style);
        var sibling = Btn("\uE896", "添加同级主题  Enter", () => Add(false)); right.Children.Add(sibling);
        var child = Btn("\uE710", "添加子主题  Tab", () => Add(true)); right.Children.Add(child);
        shell.SizeChanged += (_, _) =>
        {
            var w = shell.ActualWidth;
            title.Visibility = w >= 660 ? Visibility.Visible : Visibility.Collapsed;
            brand.Visibility = w >= 780 ? Visibility.Visible : Visibility.Collapsed;
            logo.Visibility = w >= 580 ? Visibility.Visible : Visibility.Collapsed;
            sibling.Visibility = back.Visibility = forward.Visibility = w > 550 ? Visibility.Visible : Visibility.Collapsed;
            head.Padding = new Thickness(w < 480 ? 2 : 13, 0, Math.Max(138, AppWindow.TitleBar.RightInset / Math.Max(1, shell.XamlRoot?.RasterizationScale ?? 1) + 5), 0);
        };
        var body = new Grid(); Grid.SetRow(body, 1); shell.Children.Add(body);
        body.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); body.ColumnDefinitions.Add(new());
        outline.Content = list; body.Children.Add(outline); Grid.SetColumn(view, 1); body.Children.Add(view);
        view.Children.Add(paper); paper.Children.Add(layer); paper.Children.Add(typing);
        plus.Child = new FontIcon { Glyph = "\uE710", FontSize = 13, Foreground = Ink("FFFFFF") };
        foreach (var item in new[] { plus, marquee, dragGhost, indicator }) paper.Children.Add(item);
        paper.PointerExited += (_, _) => plus.Visibility = Visibility.Collapsed;
        paper.GotFocus += (_, e) => { if (ReferenceEquals(e.OriginalSource, paper)) QueueEntry(); };
        shell.CharacterReceived += (_, e) =>
        {
            if (!busy && !composing && paper.FocusState != FocusState.Unfocused && search.FocusState == FocusState.Unfocused && edit == null && outlineBox == null && !Down(VirtualKey.Control) && !Down(VirtualKey.Menu) && e.Character > 32 && !char.IsControl(e.Character))
            {
                e.Handled = true; Edit(); if (edit != null) { edit.Text = e.Character.ToString(); edit.SelectionStart = edit.Text.Length; }
            }
        };
        var controls = Row(2); controls.Children.Add(Btn("\uE738", "缩小", () => Scale(zoom / 1.15)));
        percent.Width = 52; percent.TextAlignment = TextAlignment.Center; controls.Children.Add(percent);
        controls.Children.Add(Btn("\uE710", "放大", () => Scale(zoom * 1.15)));
        controls.Children.Add(Btn("\uE9A6", "适合窗口  Ctrl+0", Fit));
        view.Children.Add(new Border { Child = controls, Background = panel, BorderBrush = edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(4), Margin = new Thickness(18), HorizontalAlignment = A.Right, VerticalAlignment = V.Bottom });
        status.Margin = new Thickness(22, 0, 0, 31); status.VerticalAlignment = V.Bottom; status.IsHitTestVisible = false; view.Children.Add(status);
        mode.HorizontalAlignment = A.Center; mode.VerticalAlignment = V.Top; mode.Margin = new Thickness(0, 18, 0, 0); mode.IsHitTestVisible = false; view.Children.Add(mode);
        InitFind(); view.SizeChanged += (_, _) =>
        {
            view.Clip = new RectangleGeometry { Rect = new Rect(0, 0, view.ActualWidth, view.ActualHeight) };

            if (view.ActualWidth > 0 && view.ActualHeight > 0) { if (!ready) { ready = true; Fit(); DispatcherQueue.TryEnqueue(() => paper.Focus(FocusState.Programmatic)); } else if (refit) { refit = false; Fit(); } else Draw(true); }
        };
        shell.PreviewKeyDown += Keys;
        paper.PointerWheelChanged += (_, e) => { if (edit == null) { Scale(zoom * Math.Pow(1.12, e.GetCurrentPoint(paper).Properties.MouseWheelDelta / 120.0), e.GetCurrentPoint(paper).Position); e.Handled = true; } };
        paper.PointerPressed += Press; paper.PointerMoved += Move; paper.PointerReleased += Release;
        paper.PointerCaptureLost += (_, _) => EndDrag();
        paper.DoubleTapped += (_, e) => { if (edit == null && Hit(e.GetPosition(paper)) is Topic n) { sel = n; Edit(); e.Handled = true; } };
        paper.RightTapped += Context;
        AppWindow.Closing += async (_, e) => { if (closing) return; FinishLine(false); Commit(); if (busy || root.Encode() != saved) { e.Cancel = true; if (!busy && await Confirm()) { closing = true; Close(); } } };
        Activated += (_, _) => { if (ready && edit == null && outlineBox == null && !finding && !busy) { paper.Focus(FocusState.Programmatic); QueueEntry(); } };
    }

    readonly Canvas layer = new();
    void Layout()
    {
        all.Clear();
        void Measure(Topic n, Topic? p, int dir, int hue, bool visible)
        {
            all.Add(n); n.Dir = dir; n.Parent = p; n.Depth = p == null ? 0 : p.Depth + 1; n.Visible = visible;
            n.Hue = n.Color is >= 0 and < 6 ? n.Color : hue;
            var text = NodeText(n); text.Measure(new Size(242, 10000));
            n.W = Math.Max(n.Depth > 1 ? 62 : 82, text.DesiredSize.Width + (p == null ? 56 : n.Depth == 1 ? 38 : 26));
            n.H = text.DesiredSize.Height + (p == null ? 32 : n.Depth == 1 ? 22 : 16);
            int i = 0;
            foreach (var c in n.Items)
            {
                Measure(c, n, p == null ? (c.Side == 0 ? (i % 2 == 0 ? 1 : -1) : Math.Sign(c.Side)) : dir, p == null ? i % 6 : n.Hue, visible && !n.Fold); i++;
            }
            n.Span = Math.Max(n.H + 20, n.Fold ? 0 : n.Items.Sum(c => c.Span)) + (n.Depth == 1 ? 38 : 0);
        }
        Measure(root, null, 0, 0, true);
        void Place(Topic n, double x, double y)
        {
            n.X = x; n.Y = y; if (n.Fold) return;
            foreach (int d in new[] { -1, 1 })
            {
                var kids = n.Items.Where(c => c.Dir == d);
                double top = y - kids.Sum(c => c.Span) / 2;
                foreach (var c in kids)
                {
                    Place(c, x + d * (n.W / 2 + c.W / 2 + (n == root ? 96 : 62)), top + c.Span / 2); top += c.Span;
                }
            }
        }
        Place(root, 0, 0);
    }
    TextBlock NodeText(Topic n)
    {
        var t = Label(n == sel && edit != null ? (edit.Text.Length == 0 ? "　　" : edit.Text) : n.Text, n == root ? 22 : n.Depth == 1 ? 17 : n.Depth == 2 ? 15 : 14, n == root ? "FFFFFF" : Navy, n.Depth < 2);
        t.CharacterSpacing = 14; t.TextWrapping = TextWrapping.Wrap; t.MaxWidth = 242; t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = A.Center; return t;
    }
    Rect MapBounds()
    {
        var a = all.Where(n => n.Visible);
        double x = a.Min(n => n.X - n.W / 2), y = a.Min(n => n.Y - n.H / 2);
        return new Rect(x, y, a.Max(n => n.X + n.W / 2) - x, a.Max(n => n.Y + n.H / 2) - y);
    }
    void Fit()
    {
        Commit(); Layout(); var b = MapBounds();
        zoom = Math.Clamp(Math.Min((view.ActualWidth - 100) / b.Width, (view.ActualHeight - 148) / b.Height), .1, 1.2);
        dx = -(b.X + b.Width / 2) * zoom; dy = -(b.Y + b.Height / 2) * zoom - 12; Draw();
    }
    double OX => view.ActualWidth / 2 + dx;
    double OY => view.ActualHeight / 2 + dy;
    void Transform()
    {
        layer.RenderTransform = new CompositeTransform { TranslateX = OX, TranslateY = OY, ScaleX = zoom, ScaleY = zoom };
        typing.RenderTransform = new CompositeTransform { TranslateX = OX, TranslateY = OY, ScaleX = zoom, ScaleY = zoom };
        if (!dragging && edit == null && !double.IsNaN(lastX) && motion)
        {
            var t = (CompositeTransform)layer.RenderTransform;
            Animate(t, "TranslateX", lastX, OX); Animate(t, "TranslateY", lastY, OY);
            Animate(t, "ScaleX", lastZoom, zoom); Animate(t, "ScaleY", lastZoom, zoom);
        }
        lastX = OX; lastY = OY; lastZoom = zoom;
        percent.Text = $"{zoom:P0}".Replace(" ", "");
    }
    void Scale(double value, Point? pivot = null)
    {
        Commit(); var p = pivot ?? new Point(view.ActualWidth / 2, view.ActualHeight / 2);
        var next = Math.Clamp(value, .1, 3); dx += (p.X - OX) * (1 - next / zoom); dy += (p.Y - OY) * (1 - next / zoom); zoom = next; Transform();
    }
    static (Point a, Point b, Point c, Point d) Curve(Topic n)
    {
        var p = n.Parent!;
        var a = new Point(p.X + n.Dir * (p.W / 2 - (p.Depth < 2 ? 4 : 0)), p.Y + (p.Depth >= 2 ? p.H / 2 - 1 : 0));
        var d = new Point(n.X - n.Dir * (n.W / 2 - (n.Depth < 2 ? 4 : 0)), n.Y + (n.Depth >= 2 ? n.H / 2 - 1 : 0));
        var mid = (a.X + d.X) / 2; return (a, new Point(mid, a.Y), new Point(mid, d.Y), d);
    }
    void Put(UIElement v, double x, double y) { Canvas.SetLeft(v, x); Canvas.SetTop(v, y); layer.Children.Add(v); }
    void Draw(bool reveal = false)
    {
        if (!ready) return;
        plus.Visibility = Visibility.Collapsed;
        if (!group.Contains(sel)) group.Clear();
        Layout(); group.RemoveWhere(t => !t.Visible || !all.Contains(t)); if (!all.Contains(sel) || !sel.Visible) sel = root;
        if (focus != null && (!all.Contains(focus) || !focus.Visible)) focus = null;
        if (focus != null && !sel.Under(focus) && !focus.Under(sel)) focus = sel;
        if (reveal) Reveal();
        if (!paper.Children.Contains(layer)) paper.Children.Add(layer);
        layer.Children.Clear(); Transform();
        double Alpha(Topic n) => focus == null || n.Under(focus) || focus.Under(n) ? 1 : .2;
        foreach (var n in all.Where(n => n.Visible && n != root))
        {
            var (a, b, c, d) = Curve(n);
            var fig = new PathFigure { StartPoint = a }; fig.Segments.Add(new BezierSegment { Point1 = b, Point2 = c, Point3 = d });
            if (n.Depth >= 2) fig.Segments.Add(new LineSegment { Point = new Point(n.X + n.Dir * n.W / 2, d.Y) });
            var geo = new PathGeometry(); geo.Figures.Add(fig);
            Put(new Shape { Data = geo, Stroke = Ink(colors[n.Hue]), StrokeThickness = n.Depth == 1 ? 3.8 : n.Depth == 2 ? 2.1 : 1.45, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Opacity = Alpha(n) }, 0, 0);
        }
        foreach (var n in all.Where(n => n.Visible))
        {
            double x = n.X - n.W / 2, y = n.Y - n.H / 2;
            bool selected = n == sel || group.Contains(n), match = Matches(n);
            string hue = n == root ? Teal : colors[n.Hue];
            if (selected || match)
            {
                var ring = new Border
                {
                    Width = n.W + 9,
                    Height = n.H + 9,
                    CornerRadius = new CornerRadius(n == root ? 24 : n.Depth == 1 ? 18 : 12),
                    BorderThickness = new Thickness(match && selected ? 3 : match ? 1.2 : 1.7),
                    Background = Brush(Mix(canvasColor, match ? "F1AE35" : hue, match && selected ? .3 : .09)),
                    BorderBrush = Ink(match && selected ? "F19A1A" : match ? "CCAD6E" : hue),
                    Opacity = Alpha(n)
                };
                Put(ring, x - 4.5, y - 4.5); Motion(ring, n);
            }
            var frame = new Border
            {
                Width = n.W,
                Height = n.H,
                CornerRadius = new CornerRadius(n == root ? 20 : n.Depth == 1 ? 14 : 7),
                Background = n == root ? Brush(hub) : n.Depth == 1 ? Brush(pale[n.Hue]) : new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                Child = n == sel && edit != null ? null : NodeText(n),
                Opacity = Alpha(n)
            };
            Put(frame, x, y);
            if (n == sel && edit != null)
            {
                edit.Width = n.W - 10; edit.Height = n.H - 4; Canvas.SetLeft(edit, x + 5); Canvas.SetTop(edit, y + 2);
            }
            Motion(layer.Children.Last(), n);
            if (n.Fold && n.Items.Count > 0) Put(new Border { Background = Brush(Mix(colors[n.Hue], "0B1927", .27)), CornerRadius = new CornerRadius(12), Padding = new Thickness(6, 1, 6, 1), Child = Label("+" + n.Items.Count, 11, "FFFFFF", true) }, x + n.W - 14, y - 11);
        }
        positions.Clear(); foreach (var n in all.Where(t => t.Visible)) positions[n] = (n.X, n.Y);
        Outline();
        title.Text = (file == null ? root.Text : Path.GetFileNameWithoutExtension(file)) + (root.Encode() == saved ? "" : "  •");
        Title = "MindLeaf   /   " + title.Text;
        mode.Text = focus == null ? "" : "聚焦中   ·   Esc 退出";
        status.Text = group.Count > 1 ? $"已选 {group.Count} 个主题" : $"{all.Count} 个主题";
        if (starter != null && entryTopic != sel) QueueEntry();
        back.IsEnabled = undo.Count > 0; forward.IsEnabled = redo.Count > 0;
    }
    bool refit;
    void ToggleList() { Commit(); refit = true; outline.Visibility = outline.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; }

    readonly Dictionary<Topic, FrameworkElement> rows = new();
    Topic? listSource;
    Point listStart;
    int listWhere;
    Topic? listTarget;
    TextBox? outlineBox;
    void Outline()
    {
        if (outline.Visibility != Visibility.Visible || outlineBox != null || listSource != null) return;
        list.Children.Clear(); rows.Clear();
        var actions = Row(); actions.Margin = new Thickness(8, 4, 0, 4);
        actions.Children.Add(Btn("\uE70D", "折叠或展开", Fold));
        actions.Children.Add(Btn("\uE8E4", "提升层级", Promote));
        actions.Children.Add(Btn("\uE8E3", "增加缩进", Indent));
        actions.Children.Add(Btn("\uE70F", "编辑标题", () => EditLine(sel)));
        actions.Children.Add(Btn("\uE710", "添加子主题", () => Add(true)));
        list.Children.Add(actions);
        foreach (var n in all.Where(n => n.Visible))
        {
            var row = Row(0); row.Margin = new Thickness(4 + Math.Min(n.Depth, 7) * 12, 0, 0, 0);
            var tri = Btn(n.Items.Count == 0 ? "\uE915" : n.Fold ? "\uE76C" : "\uE70D", "展开或折叠", () => { SelectOnly(n); Fold(); });
            tri.IsEnabled = n.Items.Count > 0; row.Children.Add(tri);
            var text = Label(n.Text, 14, n == sel ? Teal : Navy, n == sel);
            text.TextTrimming = TextTrimming.CharacterEllipsis; text.Width = 184 - 12 * Math.Min(n.Depth, 7);
            var zone = new Border { Child = text, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), Height = 35 };
            ToolTipService.SetToolTip(zone, n.Text); row.Children.Add(zone); list.Children.Add(row); rows[n] = zone;
            zone.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed || edit != null) return;
                if (Down(VirtualKey.Control)) { Toggle(n); return; }
                if (!group.Contains(n)) group.Clear(); sel = n; listSource = n; listStart = e.GetCurrentPoint(list).Position;
                zone.CapturePointer(e.Pointer); e.Handled = true;
            };
            zone.PointerMoved += (_, e) =>
            {
                if (listSource != n || n == root) return;
                var p = e.GetCurrentPoint(list).Position;
                if (Math.Abs(p.Y - listStart.Y) < 5) { listTarget = null; return; }
                listTarget = null;
                foreach (var pair in rows)
                {
                    var b = (Border)pair.Value; var y = b.TransformToVisual(list).TransformPoint(new Point()).Y;
                    b.BorderThickness = new Thickness(0);
                    if (p.Y < y || p.Y > y + b.ActualHeight || pair.Key.Under(n)) continue;
                    listTarget = pair.Key; listWhere = listTarget == root || p.X > listStart.X + 24 ? 0 : p.Y - y < 17 ? -1 : 1;
                    b.BorderBrush = Ink(Teal); b.BorderThickness = listWhere == 0 ? new Thickness(1) : new Thickness(0, listWhere < 0 ? 2 : 0, 0, listWhere > 0 ? 2 : 0);
                }
            };
            zone.PointerReleased += (_, e) =>
            {
                if (listSource != n) return;
                var dst = listTarget; listTarget = null; listSource = null; zone.ReleasePointerCapture(e.Pointer);
                if (dst != null) { MoveGroup(dst, listWhere, dst.Dir); Outline(); }
                else if (lastRow == n && Environment.TickCount64 - lastClick < 460) { lastRow = null; EditLine(n); }
                else { lastRow = n; lastClick = Environment.TickCount64; Draw(true); paper.Focus(FocusState.Programmatic); }
                e.Handled = true;
            };
            zone.PointerCaptureLost += (_, _) => { if (listSource == n) { listSource = null; listTarget = null; } };
        }
    }
    Topic? lastRow;
    long lastClick;
    void EditLine(Topic n)
    {
        if (!rows.TryGetValue(n, out var element) || outlineBox != null) return;
        var b = (Border)element; SelectOnly(n); var box = outlineBox = new TextBox { Text = n.Text, MaxLength = 500, Width = Math.Max(96, b.ActualWidth) };
        WatchComposition(box, () => { }); b.Child = box; box.LostFocus += (_, _) => FinishLine(false); box.Focus(FocusState.Programmatic); box.SelectAll();
    }
    void FinishLine(bool cancel)
    {
        if (outlineBox == null) return; var s = outlineBox.Text.Trim(); outlineBox = null;
        if (!cancel && s != "" && s != sel.Text) { Before(); sel.Text = s; }
        Draw(true);
    }
    readonly Dictionary<Topic, (double x, double y)> positions = new();
    static void Animate(DependencyObject o, string path, double from, double to, int duration = 160)
    {
        if (Math.Abs(from - to) < .01) return;
        var a = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(duration)),
            EasingFunction = new Microsoft.UI.Xaml.Media.Animation.CubicEase { EasingMode = Microsoft.UI.Xaml.Media.Animation.EasingMode.EaseOut },
            FillBehavior = Microsoft.UI.Xaml.Media.Animation.FillBehavior.Stop
        };
        var s = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(a, o);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(a, path); s.Children.Add(a); s.Begin();
    }
    double lastX = double.NaN, lastY, lastZoom;
    void Motion(UIElement el, Topic n)
    {
        if (edit != null || dragging || !motion) return;
        if (!positions.TryGetValue(n, out var pos)) { Animate(el, "Opacity", 0, el.Opacity); return; }
        if (pos.x == n.X && pos.y == n.Y) return;
        var t = new TranslateTransform(); el.RenderTransform = t;
        Animate(t, "X", pos.x - n.X, 0); Animate(t, "Y", pos.y - n.Y, 0);
    }
    readonly bool motion = new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
    record Snapshot(string Json, int Selected, double X, double Y, double Zoom);
    Snapshot SnapshotNow() => new(root.Encode(), Math.Max(0, all.IndexOf(sel)), dx, dy, zoom);
    Snapshot? pending;
    Topic? prior;
    bool wasFolded, composing, ending;
    void Push(Snapshot s) { undo.Add(s); if (undo.Count > 80) undo.RemoveAt(0); redo.Clear(); DraftSoon(); }
    void Before() => Push(SnapshotNow());
    void History(List<Snapshot> from, List<Snapshot> to)
    {
        Commit(); if (from.Count == 0) return;
        var s = from[^1]; to.Add(SnapshotNow()); from.RemoveAt(from.Count - 1);
        root = Topic.Decode(s.Json); Layout(); sel = all[Math.Min(all.Count - 1, s.Selected)];
        dx = s.X; dy = s.Y; zoom = s.Zoom; focus = null; Draw(true); DraftSoon(); paper.Focus(FocusState.Programmatic);
    }
    void Add(bool child)
    {
        Commit(); var p = child || sel == root ? sel : sel.Parent!;
        if (p.Depth >= 100 || all.Count >= 5000) { status.Text = "已达导图容量上限"; return; }
        pending = SnapshotNow(); prior = sel; wasFolded = p.Fold; var n = new Topic(); p.Fold = false;
        if (p == root)
        {
            n.Side = !child && sel != root ? sel.Dir : root.Items.Count(t => t.Dir == 1) <= root.Items.Count(t => t.Dir < 0) ? 1 : -1;
            n.Color = p.Items.Count % 6;
        }
        p.Items.Insert(child || sel == root ? p.Items.Count : p.Items.IndexOf(sel) + 1, n); sel = n; Draw(true); Edit();
    }
    void Promote()
    {
        Commit(); group.Clear(); var p = sel.Parent; if (p?.Parent is not Topic g) return;
        Before(); p.Items.Remove(sel); g.Items.Insert(g.Items.IndexOf(p) + 1, sel); sel.Side = p.Dir;
        if (g == root) sel.Color = sel.Hue; Draw(true);
    }
    void Fold() { Commit(); if (sel.Items.Count == 0) return; Before(); sel.Fold = !sel.Fold; Draw(true); }
    readonly Canvas typing = new() { IsHitTestVisible = true };
    TextBox? composer;
    void WatchComposition(TextBox box, Action done)
    {
        box.TextCompositionStarted += (_, _) => { composer = box; composing = true; };
        box.TextCompositionChanged += (_, _) => { composer = box; composing = true; };
        box.TextCompositionEnded += (_, _) =>
        {
            if (composer != box) return;
            composer = null; composing = false;
            DispatcherQueue.TryEnqueue(() => { if (!composing) done(); });
        };
        box.LostFocus += (_, _) => { if (composer == box) { composer = null; composing = false; } };
    }
    TextBox? starter;
    Topic? entryTopic;
    bool queued;
    void QueueEntry()
    {
        if (queued) return; queued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            queued = false;
            if (!ready || closing || busy || outlineBox != null || edit != null || finding || shell.XamlRoot == null) return;
            var focused = FocusManager.GetFocusedElement(shell.XamlRoot);
            if (!ReferenceEquals(focused, paper) && (starter == null || !ReferenceEquals(focused, starter))) return;
            if (starter != null && entryTopic == sel) { starter.Focus(FocusState.Programmatic); return; }
            CreateEditor(true);
        });
    }
    void Edit() => CreateEditor(false);
    void CreateEditor(bool prepare)
    {
        if (edit != null) return;
        var previous = starter; starter = null;
        if (!prepare) group.Clear();
        var box = new TextBox
        {
            Text = prepare || pending != null ? "" : sel.Text,
            MaxLength = 500,
            MinWidth = 0,
            MinHeight = 0,
            FontSize = sel == root ? 22 : sel.Depth == 1 ? 17 : sel.Depth == 2 ? 15 : 14,
            FontWeight = sel.Depth < 2 ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            VerticalContentAlignment = V.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Padding = new Thickness(3, 0, 3, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10)
        };
        box.RequestedTheme = sel == root || dark ? ElementTheme.Dark : ElementTheme.Light;
        foreach (var key in new[] { "TextControlBackground", "TextControlBackgroundFocused", "TextControlBackgroundPointerOver", "TextControlBorderBrushFocused", "TextControlBorderBrush", "TextControlBorderBrushPointerOver" })
            box.Resources[key] = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        box.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent); box.Foreground = Ink(sel == root ? "FFFFFF" : Navy);
        box.Resources["TextControlForegroundFocused"] = box.Foreground;
        box.IsSpellCheckEnabled = false;
        WatchComposition(box, () => { if (edit == box) { Draw(true); DraftSoon(); } });
        if (prepare)
        {
            starter = box; entryTopic = sel;
            box.Opacity = 0; box.IsHitTestVisible = false; box.Width = Math.Max(72, sel.W - 10); box.Height = sel.H - 4;
            Canvas.SetLeft(box, sel.X - box.Width / 2); Canvas.SetTop(box, sel.Y - box.Height / 2);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, "为所选主题输入新标题");
            void BeginEntry()
            {
                if (starter != box || edit != null) return;
                starter = null; entryTopic = null; group.Clear(); edit = box; box.Opacity = 1; box.IsHitTestVisible = true;
                Draw(true);
            }
            box.TextCompositionStarted += (_, _) => BeginEntry();
            box.TextChanging += (_, _) => { if (box.Text.Length > 0) BeginEntry(); };
        }
        else edit = box;
        typing.Children.Add(box);
        if (!prepare) Draw(true);
        box.Focus(FocusState.Programmatic); if (!prepare) box.SelectAll();
        if (previous != null) typing.Children.Remove(previous);
        box.TextChanged += (_, _) => { if (edit != box || composing) return; Draw(true); DraftSoon(); };
        box.LostFocus += (_, _) => { if (edit == box && !ending) Commit(); };
    }
    void Commit(bool cancel = false)
    {
        if (edit == null || ending) return; ending = true; var box = edit; edit = null; composing = false;
        var s = box.Text.Trim(); typing.Children.Remove(box);
        if (pending is Snapshot snap)
        {
            pending = null;
            if (cancel || s == "")
            {
                var p = sel.Parent!; p.Items.Remove(sel); p.Fold = wasFolded; sel = prior!;
                dx = snap.X; dy = snap.Y; zoom = snap.Zoom;
            }
            else { Push(snap); sel.Text = s; }
            prior = null;
        }
        else if (!cancel && s != "" && sel.Text != s) { Before(); sel.Text = s; }
        ending = false; Draw(true); DraftSoon();
    }
    void Reveal()
    {
        var b = MapBounds();
        double Slide(double origin, double start, double span, double position, double width, double available, double margin, double bottom)
        {
            double space = available - margin - bottom;
            if (span * zoom > space) { start = position - width / 2; span = width; }
            double low = margin - start * zoom, high = available - bottom - (start + span) * zoom;
            return high >= low ? Math.Clamp(origin, low, high) - origin : 0;
        }
        dx += Slide(OX, b.X, b.Width, sel.X, sel.W, view.ActualWidth, 40, 40);
        dy += Slide(OY, b.Y, b.Height, sel.Y, sel.H, view.ActualHeight, 34, 80);
    }
    Topic? Badge(Point p) => all.FirstOrDefault(n => n.Visible && n.Fold && n.Items.Count > 0 &&
        Math.Abs((p.X - OX) / zoom - (n.X + n.W / 2)) <= 21 && Math.Abs((p.Y - OY) / zoom - (n.Y - n.H / 2)) <= 15);

    static readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Leaf", "Documents");
    static readonly string recentFile = Path.Combine(home, "recent.json");
    string draft = NewDraft();
    static string NewDraft() => Path.Combine(home, $"draft-{Environment.ProcessId}-{Guid.NewGuid():N}.leaf");
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(480) };
    void DraftSoon() { timer.Stop(); if (!closing) timer.Start(); }
    static void Atomic(string path, string data)
    {
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(tmp, data); File.Move(tmp, path, true); } finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    void FlushDraft()
    {
        timer.Stop(); if (closing || composing) return;
        try
        {
            string data = root.Encode();
            if (edit != null)
            {
                if (pending != null && string.IsNullOrWhiteSpace(edit.Text)) data = pending.Json;
                else if (!string.IsNullOrWhiteSpace(edit.Text))
                {
                    string old = sel.Text; try { sel.Text = edit.Text.Trim(); data = root.Encode(); } finally { sel.Text = old; }
                }
            }
            if (data == saved) { ClearDraft(); return; }
            Directory.CreateDirectory(home); Atomic(draft, data);
            status.Text = $"{all.Count} 个主题   ·   已暂存";
        }
        catch (Exception ex) { status.Text = "草稿保存失败 · " + ex.Message; }
    }
    void ClearDraft() { timer.Stop(); try { if (File.Exists(draft)) File.Delete(draft); } catch { } }
    string[] Recent()
    {
        try { return System.Text.Json.JsonSerializer.Deserialize<string[]>(File.ReadAllText(recentFile))?.Where(File.Exists).ToArray() ?? []; } catch { return []; }
    }
    void Remember(string path)
    {
        try { Directory.CreateDirectory(home); Atomic(recentFile, System.Text.Json.JsonSerializer.Serialize(new[] { path }.Concat(Recent()).Distinct(StringComparer.OrdinalIgnoreCase).Take(10))); } catch { }
    }
    string[] Recoverable()
    {
        try { return Directory.GetFiles(home, "draft-*.leaf").Where(f => f != draft).OrderByDescending(File.GetLastWriteTimeUtc).ToArray(); } catch { return []; }
    }
    void FilesMenu(MenuFlyout popup)
    {
        var recent = new MenuFlyoutSubItem { Text = "最近打开" }; var recovery = new MenuFlyoutSubItem { Text = "恢复草稿" };
        popup.Items.Add(recent); popup.Items.Add(recovery);
        popup.Opening += (_, _) =>
        {
            void Fill(MenuFlyoutSubItem group, string[] paths, bool recover)
            {
                group.Items.Clear(); group.IsEnabled = paths.Length > 0;
                foreach (string path in paths)
                {
                    string label = path;
                    if (recover) try { label = File.GetLastWriteTime(path).ToString("MM-dd HH:mm") + "  " + string.Concat(Topic.Decode(File.ReadAllText(path)).Text.Take(28)); } catch { continue; }
                    var i = new MenuFlyoutItem { Text = label }; i.Click += (_, _) => _ = Load(false, path, recover); group.Items.Add(i);
                }
            }
            Fill(recent, Recent(), false); Fill(recovery, Recoverable(), true);
        };
    }
    Topic? Hit(Point p) => all.LastOrDefault(n => n.Visible && Math.Abs((p.X - OX) / zoom - n.X) <= n.W / 2 + 5 && Math.Abs((p.Y - OY) / zoom - n.Y) <= n.H / 2 + 6);
    bool dragging, moved;
    Topic? source;
    Point start;
    double sx, sy;

    readonly HashSet<Topic> group = new();
    readonly TextBox search = new() { Width = 230, PlaceholderText = "搜索主题", MaxLength = 120 };
    readonly TextBlock results = Label("", 12, Muted);
    readonly StackPanel searchRow = Row();
    readonly Border findBar = new() { Visibility = Visibility.Collapsed, HorizontalAlignment = A.Right, VerticalAlignment = V.Top, Margin = new Thickness(12), Padding = new Thickness(6), CornerRadius = new CornerRadius(12), Background = Ink("FFFFFF") };
    bool finding;
    int found;
    void InitFind()
    {
        findBar.Child = searchRow; searchRow.Children.Add(search); searchRow.Children.Add(results);
        searchRow.Children.Add(Btn("\uE70E", "上一项", () => Find(-1)));
        searchRow.Children.Add(Btn("\uE70D", "下一项", () => Find(1)));
        searchRow.Children.Add(Btn("\uE711", "关闭搜索", CloseFind));
        view.Children.Add(findBar); WatchComposition(search, () => Find(0)); search.TextChanged += (_, _) => { if (!composing) Find(0); };
    }
    void OpenFind() { Commit(); finding = true; findBar.Visibility = Visibility.Visible; search.Focus(FocusState.Programmatic); search.SelectAll(); Find(0); }
    void CloseFind() { finding = false; findBar.Visibility = Visibility.Collapsed; paper.Focus(FocusState.Programmatic); Draw(); }
    bool Matches(Topic n) => finding && search.Text.Trim().Length > 0 && n.Text.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase);
    void Find(int d)
    {
        if (!finding) return;
        var matches = all.Where(Matches).ToArray();
        if (matches.Length == 0) { results.Text = search.Text.Length > 0 ? "无匹配" : ""; Draw(); return; }
        found = d == 0 ? 0 : (found + d + matches.Length) % matches.Length;
        results.Text = $"{found + 1} / {matches.Length}"; focus = null; group.Clear(); sel = matches[found];
        for (var p = sel.Parent; p != null; p = p.Parent) if (p.Fold) { p.Fold = false; DraftSoon(); }
        Center(sel, false); Draw();
    }
    (double X, double Y, double Z)? priorView;
    void Center(Topic n, bool subtree)
    {
        Layout(); var nodes = all.Where(t => t.Visible && (t == n || subtree && t.Under(n))).ToList();
        if (nodes.Count == 0) return;
        double x = nodes.Min(t => t.X - t.W / 2), y = nodes.Min(t => t.Y - t.H / 2), w = nodes.Max(t => t.X + t.W / 2) - x, h = nodes.Max(t => t.Y + t.H / 2) - y;
        zoom = Math.Clamp(Math.Min((view.ActualWidth - 130) / w, (view.ActualHeight - 160) / h), .1, subtree ? 1.5 : Math.Max(zoom, 1));
        dx = -(x + w / 2) * zoom; dy = -(y + h / 2) * zoom - 6;
    }
    void FocusBranch()
    {
        Commit(); group.Clear();
        if (focus == null)
        {
            var branch = sel == root ? root.Items.FirstOrDefault() : sel; if (branch == null) return;
            if (root.Fold) { Before(); root.Fold = false; }
            priorView = (dx, dy, zoom); focus = sel = branch; Center(sel, true);
        }
        else { focus = null; if (priorView is { } v) (dx, dy, zoom) = v; priorView = null; }
        Draw();
    }
    List<Topic> Selected()
    {
        var set = group.Contains(sel) ? group : new HashSet<Topic> { sel };
        bool HasAncestor(Topic n) { for (var p = n.Parent; p != null; p = p.Parent) if (set.Contains(p)) return true; return false; }
        return all.Where(n => set.Contains(n) && !HasAncestor(n)).ToList();
    }
    static int TreeSize(Topic t) => 1 + t.Items.Sum(TreeSize);
    static int Levels(Topic t) => 1 + t.Items.Select(Levels).DefaultIfEmpty(0).Max();
    const string BranchFormat = "Leaf.Topics.1";
    void CopyBranches()
    {
        try
        {
            var a = Selected(); var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
            var text = new System.Text.StringBuilder();
            void Append(Topic n, int depth) { text.Append('\t', depth).AppendLine(n.Text); foreach (var c in n.Items) Append(c, depth + 1); }
            foreach (var n in a) Append(n, 0);
            data.SetText(text.ToString().TrimEnd()); data.SetData(BranchFormat, new Topic("MindLeaf", a.ToArray()).Encode());
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
            status.Text = $"已复制 {a.Count} 个分支";
        }
        catch { status.Text = "无法访问剪贴板"; }
    }
    async Task Paste()
    {
        if (busy) return; busy = true; var target = sel;
        try
        {
            var data = Windows.ApplicationModel.DataTransfer.Clipboard.GetContent(); List<Topic> items = new();
            if (data.Contains(BranchFormat))
            {
                string json = (string)await data.GetDataAsync(BranchFormat);
                items = Topic.Decode(json).Items;
            }
            else if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Text))
            {
                string raw = await data.GetTextAsync(); var stack = new Stack<(int indent, Topic t)>();
                foreach (string line in raw.Split('\n'))
                {
                    var s = line.Trim(); if (s == "") continue;
                    if (s.Length > 500 || items.Count > 5000 || stack.Count > 100) throw new FormatException();
                    int indent = line.Length - line.TrimStart().Length;
                    while (stack.Count > 0 && stack.Peek().indent >= indent) stack.Pop();
                    var n = new Topic(s); if (stack.Count == 0) items.Add(n); else stack.Peek().t.Items.Add(n); stack.Push((indent, n));
                }
            }
            if (items.Count == 0 || !all.Contains(target)) return;
            if (items.Sum(TreeSize) + all.Count > 5000 || items.Max(Levels) + target.Depth > 100) throw new FormatException();
            Before(); target.Fold = false; group.Clear();
            foreach (var n in items)
            {
                if (target == root) { n.Side = target.Items.Count % 2 == 0 ? 1 : -1; n.Color = target.Items.Count % 6; }
                target.Items.Add(n); group.Add(n);
            }
            sel = items[0]; Draw(true);
        }
        catch { status.Text = "无法粘贴 · 检查内容和层级"; }
        finally { busy = false; }
    }
    void Remove()
    {
        Commit(); var nodes = Selected().Where(n => n != root).ToList(); if (nodes.Count == 0) return;
        Before(); sel = nodes.First().Parent!; foreach (var n in nodes) n.Parent!.Items.Remove(n); group.Clear(); Draw(true);
    }
    void MoveGroup(Topic target, int where, int side)
    {
        var a = Selected(); Topic parent = where == 0 ? target : target.Parent ?? target;
        if (a.Count == 0 || a.Contains(root) || a.Any(t => target.Under(t) || Levels(t) + parent.Depth > 100)) return;
        Before(); foreach (var t in a) t.Parent!.Items.Remove(t);
        var index = where == 0 ? parent.Items.Count : parent.Items.IndexOf(target) + (where > 0 ? 1 : 0);
        parent.Fold = false;
        foreach (var t in a) { t.Side = where == 0 ? side : target.Dir; t.Color = parent == root ? t.Hue : -1; parent.Items.Insert(index++, t); }
        sel = a[0]; Draw(true);
    }
    void Indent()
    {
        Commit(); if (sel.Parent is not Topic parent) return;
        int i = parent.Items.IndexOf(sel); if (i > 0) MoveGroup(parent.Items[i - 1], 0, sel.Dir);
    }
    void SelectOnly(Topic n) { group.Clear(); sel = n; }
    void Toggle(Topic n)
    {
        if (group.Count == 0) group.Add(sel);
        if (n != root) group.Remove(root); else group.Clear();
        if (!group.Add(n) && group.Count > 1) { group.Remove(n); sel = group.First(); } else sel = n;
        Draw();
    }
    readonly Border dragGhost = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed, CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 6, 10, 6), Background = Brush(Teal), Opacity = .95 };
    readonly Border indicator = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed, BorderBrush = Ink(Teal), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(9) };
    readonly Border marquee = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed, BorderBrush = Ink(Teal), BorderThickness = new Thickness(1), Background = Ink("A0DBD4"), Opacity = .42 };
    readonly Border plus = new() { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Visibility = Visibility.Collapsed, IsHitTestVisible = false };
    Topic? hovered, dropTarget;
    int placement;
    bool boxing;
    static void At(UIElement el, double x, double y) { Canvas.SetLeft(el, x); Canvas.SetTop(el, y); el.Visibility = Visibility.Visible; }
    bool OnPlus(Point p) => plus.Visibility == Visibility.Visible && Math.Abs(p.X - Canvas.GetLeft(plus) - 12) < 17 && Math.Abs(p.Y - Canvas.GetTop(plus) - 12) < 17;
    void Hover(Point p)
    {
        if (OnPlus(p) && hovered != null) return;
        hovered = Hit(p);
        if (hovered == null || edit != null) { plus.Visibility = Visibility.Collapsed; return; }
        var n = hovered; int side = n.Dir == 0 ? 1 : n.Dir;
        plus.Background = Brush(n == root ? Teal : Mix(colors[n.Hue], "0B1927", .28)); At(plus, OX + (n.X + side * n.W / 2) * zoom + side * 14 - 12, OY + n.Y * zoom - 12);
    }
    void Press(object sender, PointerRoutedEventArgs e)
    {
        var pt = e.GetCurrentPoint(paper); if (!pt.Properties.IsLeftButtonPressed || busy) return;
        if (edit != null) { if (e.OriginalSource is DependencyObject element) { for (var v = element; v != null; v = VisualTreeHelper.GetParent(v)) if (v == edit) return; } Commit(); }
        paper.Focus(FocusState.Programmatic); start = pt.Position; sx = dx; sy = dy; moved = false;
        if (OnPlus(start) && hovered is Topic add) { SelectOnly(add); Add(true); e.Handled = true; return; }
        if (Badge(start) is Topic folded) { SelectOnly(folded); Fold(); e.Handled = true; return; }
        source = Hit(start); boxing = source == null && (Down(VirtualKey.Shift) || Down(VirtualKey.Control));
        if (source != null)
        {
            if (Down(VirtualKey.Control)) { Toggle(source); return; }
            if (!group.Contains(source)) group.Clear(); sel = source; Draw();
        }
        else if (!boxing) { group.Clear(); Draw(); }
        dragging = paper.CapturePointer(e.Pointer);
    }
    void Move(object sender, PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(paper).Position;
        if (!dragging) { Hover(p); return; }
        double x = p.X - start.X, y = p.Y - start.Y;
        if (!moved && Math.Abs(x) + Math.Abs(y) < 6) return; moved = true; plus.Visibility = Visibility.Collapsed;
        if (boxing)
        {
            marquee.Width = Math.Abs(x); marquee.Height = Math.Abs(y); At(marquee, Math.Min(start.X, p.X), Math.Min(start.Y, p.Y)); return;
        }
        if (source == null || source == root) { dx = sx + x; dy = sy + y; Transform(); }
        else
        {
            var nodes = Selected(); var t = all.Where(n => n.Visible && !nodes.Any(i => n.Under(i)) &&
                Math.Abs(OX + n.X * zoom - p.X) < n.W * zoom / 2 + 20 && Math.Abs(OY + n.Y * zoom - p.Y) < n.H * zoom / 2 + 16)
                .OrderBy(n => Math.Abs(OY + n.Y * zoom - p.Y)).FirstOrDefault();
            dropTarget = t; indicator.Visibility = Visibility.Collapsed;
            string message = nodes.Count > 1 ? $"{nodes.Count} 个分支" : string.Concat(source.Text.Take(15));
            if (t != null)
            {
                double cy = OY + t.Y * zoom, cx = OX + t.X * zoom;
                placement = t == root || Math.Abs(p.Y - cy) < t.H * zoom * .26 ? 0 : Math.Sign(p.Y - cy);
                indicator.Width = t.W * zoom + 14; indicator.Height = placement == 0 ? t.H * zoom + 12 : 4;
                At(indicator, cx - indicator.Width / 2, cy + placement * (t.H * zoom / 2 + 6) - indicator.Height / 2);
                message += placement == 0 ? "  ·  作为子主题" : placement < 0 ? "  ·  插入上方" : "  ·  插入下方";
            }
            dragGhost.Child = Label(message, 13, "FFFFFF", true); At(dragGhost, p.X + 14, p.Y + 14);
        }
    }
    void EndDrag() { dragging = false; marquee.Visibility = dragGhost.Visibility = indicator.Visibility = Visibility.Collapsed; dropTarget = null; }
    void Release(object sender, PointerRoutedEventArgs e)
    {
        if (!dragging) return; var p = e.GetCurrentPoint(paper).Position; var t = dropTarget; dragging = false;
        paper.ReleasePointerCapture(e.Pointer); EndDrag();
        if (!moved) return;
        if (boxing)
        {
            group.Clear(); var rect = new Rect(start, p);
            foreach (var n in all.Where(n => n.Visible && n != root && rect.Contains(new Point(OX + n.X * zoom, OY + n.Y * zoom)))) group.Add(n);
            if (group.Count > 0) sel = group.First(); Draw();
        }
        else if (source != null && source != root && t != null) MoveGroup(t, placement, p.X < OX ? -1 : 1);
    }
    void Context(object sender, RightTappedRoutedEventArgs e)
    {
        if (edit != null || Hit(e.GetPosition(paper)) is not Topic n) return;
        sel = n; Draw(); var f = new MenuFlyout();
        void AddItem(string s, Action a) { var i = new MenuFlyoutItem { Text = s }; i.Click += (_, _) => a(); f.Items.Add(i); }
        AddItem("编辑    F2", Edit); AddItem("添加子主题    Tab", () => Add(true));
        if (n.Items.Count > 0) AddItem(n.Fold ? "展开分支" : "折叠分支", Fold);
        if (n != root)
        {
            AddItem(focus == null ? "聚焦分支" : "退出聚焦", FocusBranch);
            var sub = new MenuFlyoutSubItem { Text = "分支颜色" }; f.Items.Add(sub);
            string[] names = { "湖蓝", "薄荷", "珊瑚", "丁香", "玫红", "橄榄" };
            for (int j = 0; j < 6; j++) { int k = j; var i = new MenuFlyoutItem { Text = names[j], Foreground = Ink(colors[j]) }; i.Click += (_, _) => { Before(); n.Color = k; Draw(); }; sub.Items.Add(i); }
            if (n.Parent == root) AddItem("移到另一侧", () => { Before(); n.Side = -n.Dir; Draw(true); });
            AddItem("删除分支    Delete", Remove);
        }
        f.ShowAt(paper, e.GetPosition(paper)); e.Handled = true;
    }
    static bool Down(VirtualKey k) => (InputKeyboardSource.GetKeyStateForCurrentThread(k) & CoreVirtualKeyStates.Down) != 0;
    void Keys(object sender, KeyRoutedEventArgs e)
    {
        if (busy || composing) return;
        bool ctrl = Down(VirtualKey.Control), shift = Down(VirtualKey.Shift);
        if (outlineBox != null)
        {
            if (e.Key is VirtualKey.Enter or VirtualKey.Escape or VirtualKey.Tab)
            {
                e.Handled = true; FinishLine(e.Key == VirtualKey.Escape);
                if (e.Key == VirtualKey.Tab) { if (shift) Promote(); else Indent(); }
                paper.Focus(FocusState.Programmatic);
            }
            return;
        }
        if (finding && search.FocusState != FocusState.Unfocused)
        {
            if (e.Key == VirtualKey.Escape) { e.Handled = true; CloseFind(); }
            if (ctrl && e.Key == VirtualKey.F) { e.Handled = true; search.SelectAll(); }
            if (e.Key == VirtualKey.Enter) { e.Handled = true; Find(shift ? -1 : 1); }
            return;
        }
        if (edit != null)
        {
            if (composing) return;
            if (e.Key == VirtualKey.Escape || e.Key == VirtualKey.Enter || e.Key == VirtualKey.Tab)
            {
                e.Handled = true; bool empty = pending != null && string.IsNullOrWhiteSpace(edit.Text);
                Commit(e.Key == VirtualKey.Escape); paper.Focus(FocusState.Programmatic);
                if (e.Key == VirtualKey.Tab && shift) { if (!empty) Promote(); }
                else if (!empty && e.Key == VirtualKey.Tab) Add(true);
                else if (!empty && e.Key == VirtualKey.Enter && !ctrl) Add(false);
                return;
            }
            if (!ctrl || e.Key != VirtualKey.S) return; Commit();
        }
        // Keep the selection editor focused so the IME receives the initial keystroke.
        if (starter?.FocusState is FocusState.Keyboard or FocusState.Programmatic or FocusState.Pointer)
        {
            if (!ctrl && ((e.Key >= VirtualKey.A && e.Key <= VirtualKey.Z) || (e.Key >= VirtualKey.Number0 && e.Key <= VirtualKey.Number9) ||
              (e.Key >= VirtualKey.NumberPad0 && e.Key <= VirtualKey.NumberPad9) || (int)e.Key == 229)) return;
        }
        if (!ctrl && !Down(VirtualKey.Menu) && ((e.Key >= VirtualKey.A && e.Key <= VirtualKey.Z) ||
            (e.Key >= VirtualKey.Number0 && e.Key <= VirtualKey.Number9) || (e.Key >= VirtualKey.NumberPad0 && e.Key <= VirtualKey.NumberPad9) ||
            (int)e.Key == 229))
        {
            Edit(); return;
        }
        e.Handled = true;
        if (ctrl)
        {
            switch (e.Key)
            {
                case VirtualKey.S: _ = Save(shift); break;
                case VirtualKey.O: _ = Load(false); break;
                case VirtualKey.N: _ = Load(true); break;
                case VirtualKey.Number0: Fit(); break;
                case VirtualKey.Z: History(undo, redo); break;
                case VirtualKey.Y: History(redo, undo); break;
                case VirtualKey.F: if (shift) FocusBranch(); else OpenFind(); break;
                case VirtualKey.C: CopyBranches(); break;
                case VirtualKey.V: _ = Paste(); break;
                case VirtualKey.A: group.Clear(); foreach (var item in all.Where(t => t != root && t.Visible)) group.Add(item); if (group.Count > 0) sel = group.First(); Draw(); break;
                default: e.Handled = false; break;
            }
            return;
        }
        switch (e.Key)
        {
            case VirtualKey.Tab: if (shift) Promote(); else Add(true); break;
            case VirtualKey.Enter: Add(false); break;
            case VirtualKey.Delete: Remove(); break;
            case VirtualKey.F2: Edit(); break;
            case VirtualKey.Space: Fold(); break;
            case VirtualKey.Escape: group.Clear(); if (finding) CloseFind(); else if (focus != null) FocusBranch(); else Draw(); break;
            case VirtualKey.Left:
            case VirtualKey.Right:
            case VirtualKey.Up:
            case VirtualKey.Down:
                int x = e.Key == VirtualKey.Left ? -1 : e.Key == VirtualKey.Right ? 1 : 0, y = e.Key == VirtualKey.Up ? -1 : e.Key == VirtualKey.Down ? 1 : 0;
                var next = all.Where(n => n.Visible && (n.X - sel.X) * x + (n.Y - sel.Y) * y > 1).OrderBy(n => Math.Abs(n.X - sel.X) * (x == 0 ? 4 : 1) + Math.Abs(n.Y - sel.Y) * (y == 0 ? 4 : 1)).FirstOrDefault();
                if (next != null) { sel = next; Draw(true); }
                break;
            default: e.Handled = false; break;
        }
    }
    async Task<bool> Confirm()
    {
        if (root.Encode() == saved) return true;
        busy = true;
        var dlg = new ContentDialog { XamlRoot = shell.XamlRoot, Title = "保存当前导图？", Content = "未保存的修改将丢失。", PrimaryButtonText = "保存", SecondaryButtonText = "放弃修改", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Primary };
        var result = await dlg.ShowAsync(); busy = false;
        return result == ContentDialogResult.Secondary || result == ContentDialogResult.Primary && await Save(false);
    }
    void Init(object picker) => WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
    async Task Load(bool blank, string? requested = null, bool recovery = false)
    {
        Commit(); if (finding) CloseFind(); if (busy || !await Confirm()) return; busy = true;
        try
        {
            string? path = null; Topic next;
            if (blank) next = new Topic("中心主题");
            else
            {
                if (requested == null)
                {
                    var pick = new FileOpenPicker(); Init(pick); pick.FileTypeFilter.Add(".leaf"); var f = await pick.PickSingleFileAsync(); if (f == null) return;
                    path = f.Path;
                }
                else path = requested; if (new FileInfo(path).Length > 16000000) throw new FormatException("文件过大");
                next = Topic.Decode(File.ReadAllText(path));
            }
            ClearDraft(); draft = NewDraft(); file = recovery ? null : path; if (file != null) Remember(file); sel = root = next; saved = recovery ? "" : root.Encode(); if (recovery) DraftSoon(); undo.Clear(); redo.Clear(); focus = null; Fit(); if (blank) Edit();
        }
        catch (Exception ex) { status.Text = "打开失败 · " + ex.Message; }
        finally { busy = false; }
    }
    async Task<bool> Save(bool ask, bool svg = false)
    {
        Commit(); if (busy) return false; busy = true;
        try
        {
            string? path = file;
            if (ask || path == null)
            {
                var pick = new FileSavePicker(); Init(pick);
                pick.FileTypeChoices.Add(svg ? "SVG 矢量图" : "MindLeaf 思维导图", new List<string> { svg ? ".svg" : ".leaf" });
                pick.SuggestedFileName = string.Concat(root.Text.Take(55).Where(c => !Path.GetInvalidFileNameChars().Contains(c))).Trim();
                var f = await pick.PickSaveFileAsync(); if (f == null) return false; path = f.Path;
            }
            string data = svg ? Svg() : root.Encode(); var temp = path + "." + Guid.NewGuid() + ".tmp";
            File.WriteAllText(temp, data); File.Move(temp, path, true);
            if (!svg) { file = path; Remember(path); ClearDraft(); saved = data; Draw(); }
            status.Text = svg ? "已导出 SVG" : "已保存到 " + path; return true;
        }
        catch (Exception ex) { status.Text = "保存失败 · " + ex.Message; return false; }
        finally { busy = false; }
    }
    string Svg()
    {
        var b = MapBounds(); var s = new System.Text.StringBuilder();
        void Line(FormattableString line) => s.AppendLine(FormattableString.Invariant(line));
        Line($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='{b.X - 40} {b.Y - 40} {b.Width + 80} {b.Height + 80}' font-family='Microsoft YaHei UI, sans-serif' text-anchor='middle'>");
        Line($"<rect x='{b.X - 40}' y='{b.Y - 40}' width='{b.Width + 80}' height='{b.Height + 80}' fill='#{canvasColor}'/>");
        foreach (var n in all.Where(n => n.Visible && n != root))
        {
            var (a, u, v, d) = Curve(n); Line($"<path fill='none' stroke='#{colors[n.Hue]}' stroke-width='3' d='M{a.X} {a.Y} C{u.X} {u.Y} {v.X} {v.Y} {d.X} {d.Y}'/>");
        }
        foreach (var n in all.Where(n => n.Visible))
        {
            if (n.Depth >= 2) Line($"<path stroke='#{colors[n.Hue]}' stroke-width='2' d='M{n.X - n.W / 2} {n.Y + n.H / 2 - 1}h{n.W}'/>");
            else Line($"<rect x='{n.X - n.W / 2}' y='{n.Y - n.H / 2}' width='{n.W}' height='{n.H}' rx='14' fill='#{(n == root ? hub : n.Depth == 1 ? pale[n.Hue] : canvasColor)}'/>");
            var lines = n.Text.EnumerateRunes().Select(r => r.ToString()).Chunk(n == root ? 10 : n.Depth == 1 ? 13 : 15).ToArray(); double size = Math.Min(n == root ? 21 : n.Depth == 1 ? 16 : 14, (n.H - 4) / lines.Length / 1.2);
            for (int i = 0; i < lines.Length; i++) Line($"<text x='{n.X}' y='{n.Y + size * .34 + (i - (lines.Length - 1) * .5) * size * 1.2}' font-size='{size}' fill='#{(n == root ? "FFFFFF" : dark ? "EEF3FC" : Navy)}'>{System.Security.SecurityElement.Escape(string.Concat(lines[i]))}</text>");
        }
        return s.Append("</svg>").ToString();
    }
}
