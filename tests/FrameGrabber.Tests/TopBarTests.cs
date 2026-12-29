using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace FrameGrabber.Tests;

/// <summary>The main window's two rows: icon, name, open video, gear and window buttons, with the menus below.</summary>
[Collection("ui")]
public sealed class TopBarTests(Ui ui)
{
    private const int HitTest = 0x84, DoubleClick = 0xA3;
    private const int Client = 1, Caption = 2, MaxButton = 9, LeftEdge = 10, RightEdge = 11;

    [DllImport("user32.dll")] private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    public static TheoryData<double, double> Sizes => new() { { 1240, 840 }, { 760, 560 } };

    private static MainWindow Open(double width = 1240, double height = 840)
    {
        var window = new MainWindow();
        window.Show();
        window.WindowState = WindowState.Normal;
        (window.Width, window.Height) = (width, height);
        Ui.Settle();
        return window;
    }

    private static void OpenVideo(MainWindow window, string name)
    {
        var video = new VideoInfo(@"C:\made-up\" + name, name, TimeSpan.FromSeconds(90), 1920, 1080, "h264", "yuv420p", 8, "", false, false, "", "", 24, []);
        typeof(MainWindow).GetField("video", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(window, video);
        ShowTitle(window);
    }

    private static void ShowTitle(MainWindow window)
    {
        typeof(MainWindow).GetMethod("ShowTitle", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
        Ui.Settle();
    }

    private static FrameworkElement Part(MainWindow window, string name) => Ui.Named<FrameworkElement>(window, name);
    private static Rect Place(MainWindow window, FrameworkElement part) => new(part.TranslatePoint(new Point(), Part(window, "Root")), part.RenderSize);
    private static Rect Place(MainWindow window, string name) => Place(window, Part(window, name));
    private static MenuItem[] Menus(MainWindow window) => Ui.Named<Menu>(window, "MenuBar").Items.OfType<MenuItem>().ToArray();
    private static string TextOf(MainWindow window) => string.Concat(((TextBlock)Part(window, "OpenVideoText")).Inlines.OfType<Run>().Select(r => r.Text));

    private static int Hit(MainWindow window, Point at)
    {
        var p = Part(window, "Root").PointToScreen(at);
        return (int)SendMessage(new WindowInteropHelper(window).Handle, HitTest, 0, ((int)p.Y << 16) | ((int)p.X & 0xFFFF));
    }

    private static Point Middle(Rect r) => new(r.Left + r.Width / 2, r.Top + r.Height / 2);

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Everything_has_its_size_and_place(double width, double height) => ui.Run(() =>
    {
        var window = Open(width, height);
        OpenVideo(window, new string('W', 200) + ".mkv");
        var total = Part(window, "Root").ActualWidth;
        var parts = new[] { "AppIcon", "Wordmark", "OpenVideoText", "PreferencesButton", "CaptionButtons" }.Select(n => Place(window, n)).ToArray();
        for (var i = 1; i < parts.Length; i++) Assert.True(parts[i].Left >= parts[i - 1].Right - 0.01, $"{parts[i]} starts before {parts[i - 1]} ends");
        // Within a pixel, since sizes are rounded to whole screen pixels.
        Assert.Equal((14.0, 20.0), (parts[0].Left, parts[0].Width), Near);
        Assert.Equal(8, parts[1].Left - parts[0].Right, 1.0);
        Assert.Equal((36.0, 32.0), (parts[3].Width, parts[3].Height), Near);
        Assert.Equal(6, parts[4].Left - parts[3].Right, 1.0);
        Assert.Equal(138, parts[4].Width, 2.0); // three buttons, each rounded
        Assert.Equal(40, parts[4].Height, 1.0);
        Assert.Equal(total, parts[4].Right, 1.0);

        var menus = Menus(window).Select(m => Place(window, m)).ToArray();
        Assert.Equal(4, menus.Length);
        Assert.Equal((10.0, 40.0), (menus[0].Left, menus[0].Top), Near);
        for (var i = 0; i < menus.Length; i++)
        {
            Assert.Equal(26, menus[i].Height, 1.0);
            Assert.True(menus[i].Right <= total);
            if (i > 0) Assert.Equal(2, menus[i].Left - menus[i - 1].Right, 1.0);
        }
        Assert.Equal(72, Place(window, "BodyScroller").Top, 1.0);
    });

    private static readonly IEqualityComparer<(double, double)> Near = EqualityComparer<(double, double)>.Create((a, b) => Math.Abs(a.Item1 - b.Item1) <= 1 && Math.Abs(a.Item2 - b.Item2) <= 1);

    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_first_row_drags_and_the_second_does_not(double width, double height) => ui.Run(() =>
    {
        var window = Open(width, height);
        OpenVideo(window, "clip.mkv");
        foreach (var name in new[] { "AppIcon", "Wordmark", "OpenVideoText" }) Assert.Equal(Caption, Hit(window, Middle(Place(window, name))));
        Assert.Equal(Client, Hit(window, Middle(Place(window, "PreferencesButton"))));
        Assert.Equal(Client, Hit(window, Middle(Place(window, "MinimizeButton"))));
        Assert.Equal(Client, Hit(window, Middle(Place(window, "CloseButton"))));
        Assert.Equal(MaxButton, Hit(window, Middle(Place(window, "MaximizeButton")))); // Windows shows snap layouts there
        foreach (var menu in Menus(window)) Assert.Equal(Client, Hit(window, Middle(Place(window, menu))));
        foreach (var y in new[] { 42.0, 56, 70 }) Assert.Equal(Client, Hit(window, new Point(width / 2, y)));
        // Both sides still resize the window beside the menus.
        Assert.Equal(LeftEdge, Hit(window, new Point(2, 56)));
        Assert.Equal(RightEdge, Hit(window, new Point(Part(window, "Root").ActualWidth - 2, 56)));
    });

    [Fact]
    public void A_double_click_maximizes_and_restores() => ui.Run(() =>
    {
        var window = Open();
        var handle = new WindowInteropHelper(window).Handle;
        var button = Ui.Named<Button>(window, "MaximizeButton");
        Assert.Equal(("\uE922", "Maximize"), (button.Content, AutomationProperties.GetName(button)));
        SendMessage(handle, DoubleClick, Caption, 0);
        Ui.Settle();
        Assert.Equal(WindowState.Maximized, window.WindowState);
        Assert.Equal(("\uE923", "Restore down"), (button.Content, AutomationProperties.GetName(button)));
        Assert.True(Part(window, "Root").Margin.Top > 0); // clear of the screen's edge
        Assert.Equal(MaxButton, Hit(window, Middle(Place(window, button))));
        Assert.Equal(Client, Hit(window, new Point(500, 42)));
        SendMessage(handle, DoubleClick, Caption, 0);
        Ui.Settle();
        Assert.Equal(WindowState.Normal, window.WindowState);
        Assert.Equal(1240, window.ActualWidth, 1.0);
    });

    [Fact]
    public void The_open_video_is_named_beside_the_chip() => ui.Run(() =>
    {
        var window = Open();
        Assert.Equal("", TextOf(window));
        OpenVideo(window, "clip.mkv");
        Assert.StartsWith("— clip.mkv", TextOf(window));
        Assert.Contains("1920 × 1080 · h264 8-bit · 24 fps · 00:01:30.00", TextOf(window));
        Assert.Equal("clip.mkv - FrameGrabber", window.Title);
        typeof(MainWindow).GetField("video", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(window, null);
        ShowTitle(window);
        Assert.Equal("", TextOf(window));
    });

    [Fact]
    public void The_gear_opens_Preferences() => ui.Run(() =>
    {
        var window = Open();
        var gear = Ui.Named<Button>(window, "PreferencesButton");
        Assert.Equal(("Preferences (Ctrl+,)", "Preferences"), (gear.ToolTip, AutomationProperties.GetName(gear)));
        Assert.Same(FrameCommands.Preferences, gear.Command);
        Assert.True(gear.IsEnabled);
        // As a screen reader presses it.
        var press = (IInvokeProvider)new ButtonAutomationPeer(gear).GetPattern(PatternInterface.Invoke);
        Ui.During(() => { press.Invoke(); Ui.Settle(); }, w => Assert.IsType<PreferencesWindow>(w));
    });

    [Fact]
    public void The_menus_keep_their_names_and_open_below_themselves() => ui.Run(() =>
    {
        var window = Open();
        Assert.Equal(["_File", "_Edit", "_Navigate", "_Help"], Menus(window).Select(m => (string)m.Header));
        foreach (var menu in Menus(window))
        {
            var popup = (Popup)menu.Template.FindName("PART_Popup", menu);
            // The popup itself: opened through its menu, it closes at once on a hidden desktop, where menus can't capture the mouse.
            popup.SetBinding(Popup.IsOpenProperty, new Binding { Source = true, Mode = BindingMode.OneWay });
            Ui.Settle();
            Assert.True(popup.IsOpen);
            var card = (Border)popup.Child;
            var button = menu.PointToScreen(new Point());
            var scale = VisualTreeHelper.GetDpi(window).DpiScaleX;
            var at = card.PointToScreen(new Point());
            Assert.Equal(-4, (at.X - button.X) / scale, 1.0);
            Assert.Equal(30, (at.Y - button.Y) / scale, 1.0);
            popup.SetBinding(Popup.IsOpenProperty, new Binding { Source = false, Mode = BindingMode.OneWay });
        }
    });

    [Fact]
    public void No_text_in_the_bar_is_cut_by_rounding() => ui.Run(() =>
    {
        var window = Open();
        OpenVideo(window, "clip.mkv");
        // Whether a label's width rounds up or down depends on the label, so many are tried as well as the real ones.
        foreach (var label in new[] { "File", "" }.Concat(Enumerable.Range(1, 40).Select(n => new string('i', n) + "e")))
        {
            if (label != "") Menus(window)[0].Header = label;
            Ui.Settle();
            foreach (var row in new[] { "TitleBar", "MenuRow" })
                foreach (var text in Ui.All<TextBlock>(Part(window, row)))
                    for (FrameworkElement? around = text; around is not null && around.Name != row; around = VisualTreeHelper.GetParent(around) as FrameworkElement)
                        if (LayoutInformation.GetLayoutClip(around) is { } clip)
                            Assert.True(clip.Bounds.Right >= Bounds(text, around).Right - 0.01, $"\"{label}\": {around} cuts \"{text.Text}\" at {clip.Bounds.Right}");
        }
    });

    private static Rect Bounds(FrameworkElement part, Visual around) => part == around ? new Rect(part.RenderSize) : part.TransformToAncestor(around).TransformBounds(new Rect(part.RenderSize));

    [Fact]
    public void The_focus_ring_is_whole_on_every_menu_and_the_gear() => ui.Run(() =>
    {
        var window = Open();
        window.Activate();
        var menus = Menus(window);
        foreach (var control in menus.Cast<Control>().Append(Ui.Named<Button>(window, "PreferencesButton")))
        {
            Assert.NotNull(control.FocusVisualStyle);
            Assert.True(control.Focusable && control.IsTabStop);
            var ring = Place(window, control);
            ring.Inflate(2, 2);
            Assert.True(ring.Left >= 0 && ring.Top >= 0);
            Assert.DoesNotContain(menus.Where(m => m != control), m => Rect.Intersect(ring, Place(window, m)) is { IsEmpty: false, Width: > 1 });
        }
    });

    [Fact]
    public void The_name_is_readable_in_both_themes_with_every_accent() => ui.Run(() =>
    {
        var window = Open();
        var chip = (Border)Part(window, "Wordmark");
        var words = ((TextBlock)chip.Child).Inlines.OfType<Run>().ToArray();
        Assert.Equal(["Frame", "Grabber"], words.Select(w => w.Text));
        var fill = ((SolidColorBrush)chip.Background).Color;
        foreach (var mode in new[] { "Dark", "Light" })
            foreach (var tint in Theme.Tints)
            {
                Theme.Apply(mode, tint.Name);
                Assert.Equal(tint.Dark, ((SolidColorBrush)words[1].Foreground).Color);
                byte Mix(byte over, byte under) => (byte)(over * fill.A / 255d + under * (1 - fill.A / 255d));
                var surface = Luminance(Color.FromRgb(Mix(fill.R, Theme.Base.R), Mix(fill.G, Theme.Base.G), Mix(fill.B, Theme.Base.B)));
                foreach (var word in words)
                    Assert.True((Luminance(((SolidColorBrush)word.Foreground).Color) + 0.05) / (surface + 0.05) >= 3, $"{word.Text}, {tint.Name}, {mode}");
            }
    });

    private static double Luminance(Color c)
    {
        static double Channel(byte value) { var v = value / 255d; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }
}
