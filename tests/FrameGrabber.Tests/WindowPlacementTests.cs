using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace FrameGrabber.Tests;

/// <summary>Where a saved window opens, on made-up monitors.</summary>
public class WindowPlacementMathTests
{
    // A 150% main monitor with its taskbar at the bottom, a 100% one left of it, and one above it.
    private static readonly MonitorArea Main = Monitor("MAIN", 0, 0, 2560, 1440, 1.5, primary: true);
    private static readonly MonitorArea Left = Monitor("LEFT", -1920, 200, 1920, 1080, 1);
    private static readonly MonitorArea Above = Monitor("ABOVE", 300, -1080, 1920, 1080, 1);
    private static readonly MonitorArea[] All = [Main, Left, Above];

    private static MonitorArea Monitor(string name, double x, double y, double w, double h, double scale, bool primary = false) =>
        new(name, new(x, y, w, h), new(x, y, w, h - 48 * scale), scale, primary);

    private static SavedPlacement Saved(MonitorArea on, double x, double y, double w, double h) => new(new(x, y, w, h), false, on.Name, on.Bounds, on.Scale);
    private static PixelRect Open(SavedPlacement saved, params MonitorArea[] monitors) => WindowPlacement.Resolve(saved, monitors, m => new Size(300 * m.Scale, 200 * m.Scale));

    private static void InReach(PixelRect r, MonitorArea on)
    {
        double frame = Math.Ceiling(8 * on.Scale);
        Assert.InRange(r.Left, on.Work.Left - frame, on.Work.Right);
        Assert.InRange(r.Top, on.Work.Top, on.Work.Bottom);
        Assert.True(r.Right <= on.Work.Right + frame && r.Bottom <= on.Work.Bottom + frame, $"{r} is off {on.Work}");
    }

    [Fact]
    public void A_place_that_is_still_there_is_kept_exactly()
    {
        foreach (var saved in new[]
        {
            Saved(Main, 200, 100, 1500, 900),
            Saved(Left, -1800, 300, 1000, 700),
            Saved(Above, 400, -1000, 1000, 700),
            Saved(Left, -400, 300, 1000, 700), // across two monitors
            Saved(Left, -1928, 200, 976, 1040), // snapped to the left half, with its invisible frame off the edge
        })
            Assert.Equal(saved.Normal, Open(saved, All));
    }

    [Fact]
    public void A_missing_monitor_moves_the_window_to_one_that_is_there()
    {
        var left = Open(Saved(Left, -1800, 300, 1000, 700), Main);
        InReach(left, Main);
        Assert.Equal((1500, 1050), (left.Width, left.Height)); // the same size to look at, at 150%
        InReach(Open(Saved(Above, 400, -1000, 1000, 700), Main, Left), Main);
    }

    [Fact]
    public void A_window_follows_its_monitor_when_that_moves_or_changes_scale()
    {
        var moved = Monitor("LEFT", 2560, 0, 1920, 1080, 1);
        Assert.Equal(new PixelRect(2680, 100, 1000, 700), Open(Saved(Left, -1800, 300, 1000, 700), Main, moved));
        var larger = Left with { Scale = 1.25 };
        Assert.Equal(new PixelRect(-1770, 325, 1250, 875), Open(Saved(Left, -1800, 300, 1000, 700), Main, larger));
        // Windows gave the monitor in that place another name.
        Assert.Equal(new PixelRect(-1800, 300, 1000, 700), Open(Saved(Left, -1800, 300, 1000, 700), Main, Left with { Name = "OTHER" }));
    }

    [Fact]
    public void Off_screen_or_too_big_is_brought_back_whole()
    {
        InReach(Open(Saved(Main, 2400, 1300, 1500, 900), Main), Main);
        InReach(Open(Saved(Main, 200, -600, 1500, 900), Main), Main); // title bar above the screen
        InReach(Open(Saved(Main, 9000, 9000, 1500, 900), All), Main);
        InReach(Open(Saved(Left, -1900, 210, 5000, 4000), All), Left);
    }

    [Fact]
    public void A_screen_smaller_than_the_window_can_be_keeps_the_title_bar_in_reach()
    {
        var tiny = Monitor("MAIN", 0, 0, 400, 300, 1, primary: true);
        var r = WindowPlacement.Fit(new(100, 100, 900, 600), tiny, [tiny], new Size(800, 500), 8);
        Assert.Equal((-8, 0), (r.Left, r.Top));
    }
}

/// <summary>Real windows, saving to the test run's throw-away data folder.</summary>
[Collection("ui")]
public class WindowPlacementTests(Ui ui)
{
    private static Window Make(string name)
    {
        var w = new Window { Width = 500, Height = 400, MinWidth = 300, MinHeight = 200, WindowStartupLocation = WindowStartupLocation.CenterScreen, ShowInTaskbar = false };
        WindowPlacement.Track(w, name);
        return w;
    }

    private static string Fresh() => "test-" + Guid.NewGuid().ToString("N");

    private static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static Rect Bounds(Window w) => new(w.Left, w.Top, w.ActualWidth, w.ActualHeight);

    private static void Same(Rect expected, Rect actual)
    {
        Assert.Equal(expected.Left, actual.Left, 1.0);
        Assert.Equal(expected.Top, actual.Top, 1.0);
        Assert.Equal(expected.Width, actual.Width, 1.0);
        Assert.Equal(expected.Height, actual.Height, 1.0);
    }

    private static Rect MoveIn(Window w)
    {
        w.Left = SystemParameters.WorkArea.Left + 60; w.Top = SystemParameters.WorkArea.Top + 50; w.Width = 620; w.Height = 440;
        Ui.Settle();
        return Bounds(w);
    }

    [Fact]
    public void A_window_reopens_where_it_was_closed() => ui.Run(() =>
    {
        string name = Fresh();
        var first = Make(name);
        first.Show();
        var place = MoveIn(first);
        first.Close();
        var second = Make(name);
        second.Show();
        Same(place, Bounds(second));
    });

    [Fact]
    public void A_move_is_saved_shortly_after_without_closing() => ui.Run(() =>
    {
        string name = Fresh();
        var w = Make(name);
        w.Show();
        MoveIn(w);
        Pump(900);
        var saved = WindowPlacement.Load(name);
        Assert.NotNull(saved);
        Assert.Equal(620 * saved.Scale, saved.Normal.Width, 1.0);
        Assert.False(saved.Maximized);
    });

    [Fact]
    public void Maximized_comes_back_with_the_size_to_restore_to() => ui.Run(() =>
    {
        string name = Fresh();
        var first = Make(name);
        first.Show();
        var place = MoveIn(first);
        first.WindowState = WindowState.Maximized;
        Ui.Settle();
        first.Close();
        Assert.True(WindowPlacement.Load(name)!.Maximized);
        var second = Make(name);
        second.Show();
        Ui.Settle();
        Assert.Equal(WindowState.Maximized, second.WindowState);
        Assert.True(second.ActualWidth > place.Width);
        second.WindowState = WindowState.Normal;
        Ui.Settle();
        Same(place, Bounds(second));
    });

    [Fact]
    public void Minimized_never_comes_back_minimized() => ui.Run(() =>
    {
        string name = Fresh();
        var first = Make(name);
        first.Show();
        var place = MoveIn(first);
        first.WindowState = WindowState.Minimized;
        Ui.Settle();
        first.Close();
        var second = Make(name);
        second.Show();
        Assert.Equal(WindowState.Normal, second.WindowState);
        Same(place, Bounds(second));
    });

    [Fact]
    public void Damaged_or_missing_values_open_at_the_default_size_in_the_middle() => ui.Run(() =>
    {
        string name = Fresh();
        var plain = Make(name);
        plain.Show();
        var normal = Bounds(plain);
        plain.Close();
        Assert.Equal(500, normal.Width, 1.0);
        foreach (string text in new[] { "", "{ not json", "[1,2]", "{\"NAME\":5}", "{\"NAME\":{\"Normal\":\"x\"}}", "{\"NAME\":{}}", "{\"NAME\":{},\"NAME\":{}}",
            "{\"NAME\":{\"Normal\":{\"Left\":0,\"Top\":0,\"Width\":-5,\"Height\":0},\"Maximized\":true,\"Monitor\":\"X\",\"MonitorBounds\":{},\"Scale\":0}}" })
        {
            File.WriteAllText(WindowPlacement.FilePath, text.Replace("NAME", name));
            var w = Make(name);
            w.Show();
            Same(normal, Bounds(w));
            Assert.Equal(WindowState.Normal, w.WindowState);
            w.Close();
            Assert.NotNull(WindowPlacement.Load(name)); // and it is saved again after that
        }
    });

    [Fact]
    public void An_off_screen_place_opens_on_screen() => ui.Run(() =>
    {
        string name = Fresh();
        WindowPlacement.Save(name, new SavedPlacement(new(-50000, -50000, 900, 700), false, "GONE", new(-51000, -51000, 1920, 1080), 1));
        var w = Make(name);
        w.Show();
        var saved = WindowPlacement.Monitors();
        w.Close();
        var r = WindowPlacement.Load(name)!.Normal;
        Assert.Contains(saved, m => m.Work.Overlap(r) > 0.9 * r.Width * r.Height || r.Width >= m.Work.Width);
    });

    [Fact]
    public void Each_window_of_the_app_remembers_its_place() => ui.Run(() =>
    {
        PreferencesWindow Preferences() => new(new AppSettings(), "X:", _ => { });
        Rect place = default;
        Ui.During(() => Preferences().ShowDialog(), w =>
        {
            w.Left = SystemParameters.WorkArea.Left + 30; w.Top = SystemParameters.WorkArea.Top + 20; w.Width = 800; w.Height = 560;
            Ui.Settle();
            place = Bounds(w);
            Ui.Click(Ui.Named<Button>(w, "CancelButton"));
        });
        Ui.During(() => Preferences().ShowDialog(), w => Same(place, Bounds(w)));

        var main = new MainWindow();
        main.Show();
        main.Width = 1000; main.Height = 600;
        Ui.Settle();
        place = Bounds(main);
        main.Close();
        main = new MainWindow();
        main.Show();
        Same(place, Bounds(main));
    });

    [Fact]
    public void A_window_sized_by_its_content_keeps_its_place_but_not_an_old_size() => ui.Run(() =>
    {
        Rect place = default;
        Ui.During(() => new ShortcutsWindow().ShowDialog(), w =>
        {
            w.Left = SystemParameters.WorkArea.Left + 40; w.Top = SystemParameters.WorkArea.Top + 10;
            Ui.Settle();
            place = Bounds(w);
        });
        var saved = WindowPlacement.Load("Shortcuts")!;
        WindowPlacement.Save("Shortcuts", saved with { Normal = saved.Normal with { Width = 300, Height = 200 } });
        Ui.During(() => new ShortcutsWindow().ShowDialog(), w => { Ui.Settle(); Same(place, Bounds(w)); });
    });

    private static readonly PixelRect SomeScreen = new(0, 0, 1920, 1080);

    /// <summary>Opens a window while another program holds windows.json for longer than FrameGrabber tries, then lets go of the file.</summary>
    private static T OpenWhileHeld<T>(Func<T> make) where T : Window
    {
        T window;
        using (File.Open(WindowPlacement.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            window = make();
            window.Show();
            Ui.Settle();
            Pump(700); // past the save that follows a move
        }
        return window;
    }

    /// <summary>A good place for a window, saved, which isn't the one it opens at by default.</summary>
    private static string SaveGoodPlace(string name)
    {
        var screen = WindowPlacement.Monitors().First(m => m.Primary);
        WindowPlacement.Save(name, new SavedPlacement(new(screen.Work.Left + 33, screen.Work.Top + 22, 960 * screen.Scale, 608 * screen.Scale), false, screen.Name, screen.Bounds, screen.Scale));
        return File.ReadAllText(WindowPlacement.FilePath);
    }

    [Fact]
    public void Closing_the_main_window_keeps_a_place_that_could_not_be_read() => ui.Run(() =>
    {
        var before = SaveGoodPlace("Main");
        var main = OpenWhileHeld(() => new MainWindow());
        Pump(700);
        main.Close();
        Assert.Equal(before, File.ReadAllText(WindowPlacement.FilePath));
    });

    [Fact]
    public void Minimizing_or_hiding_a_window_does_not_save_the_place_it_got_by_default() => ui.Run(() =>
    {
        var before = SaveGoodPlace("Main");
        var main = OpenWhileHeld(() => new MainWindow());
        main.WindowState = WindowState.Minimized;
        Pump(700);
        main.WindowState = WindowState.Normal;
        Pump(700);
        main.Hide();
        main.Close();
        Assert.Equal(before, File.ReadAllText(WindowPlacement.FilePath));
    });

    [Fact]
    public void Moving_the_main_window_after_its_place_could_not_be_read_saves_it() => ui.Run(() =>
    {
        SaveGoodPlace("Main");
        WindowPlacement.Save("Other", new SavedPlacement(new(1, 2, 300, 400), false, "X", SomeScreen, 1));
        var main = OpenWhileHeld(() => new MainWindow());
        main.Left += 35; main.Top += 15;
        Ui.Settle();
        var place = Bounds(main);
        main.Close();
        Assert.NotNull(WindowPlacement.Load("Other"));
        main = new MainWindow();
        main.Show();
        Same(place, Bounds(main));
    });

    [Fact]
    public void Resizing_or_maximizing_after_its_place_could_not_be_read_saves_it() => ui.Run(() =>
    {
        SaveGoodPlace("Main");
        var main = OpenWhileHeld(() => new MainWindow());
        main.Width -= 40;
        Ui.Settle();
        var place = Bounds(main);
        main.Close();
        var saved = WindowPlacement.Load("Main")!;
        Assert.Equal(place.Width * saved.Scale, saved.Normal.Width, 1.5);

        main = OpenWhileHeld(() => new MainWindow());
        main.WindowState = WindowState.Maximized;
        Ui.Settle();
        main.Close();
        Assert.True(WindowPlacement.Load("Main")!.Maximized);
    });

    [Fact]
    public void A_window_sized_by_its_content_also_keeps_a_place_that_could_not_be_read() => ui.Run(() =>
    {
        var before = SaveGoodPlace("Shortcuts");
        OpenWhileHeld(() => new ShortcutsWindow()).Close();
        Assert.Equal(before, File.ReadAllText(WindowPlacement.FilePath));
    });

    [Fact]
    public void A_briefly_held_file_still_opens_the_main_window_in_its_place() => ui.Run(() =>
    {
        SaveGoodPlace("Main");
        var good = WindowPlacement.Load("Main")!;
        var held = File.Open(WindowPlacement.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = new Thread(() => { Thread.Sleep(60); held.Dispose(); });
        release.Start();
        Assert.Equal(good, WindowPlacement.Load("Main"));
        release.Join();
        var main = new MainWindow();
        main.Show();
        main.Close();
        Assert.Equal(good.Normal, WindowPlacement.Load("Main")!.Normal);
    });
}
