using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FrameGrabber.Tests;

/// <summary>
/// Checking for updates from the Help menu and what follows, with a made-up release and no downloads: every result shows in
/// one window, the same as in the other Warm Butter apps.
/// </summary>
[Collection("ui")]
public sealed class UpdateWindowTests(Ui ui)
{
    private const string Page = "https://github.com/dgoldwas/FrameGrabber/releases/tag/v2099.01.02.1";
    private static readonly string Mine = UpdateService.CurrentVersion;
    private static readonly AvailableUpdate Newer = new("2099.01.02.1", "FrameGrabber 2099.01.02.1", Page, "FrameGrabber-2099.01.02.1-Setup.exe", "https://example.invalid/setup", 54_525_952, null);

    /// <summary>A main window whose updates come from here.</summary>
    private sealed class Rig
    {
        public readonly MainWindow Window = new();
        public readonly List<string> Installed = [], Pages = [];
        public int Checks;
        public Func<Task<AvailableUpdate?>> Check = () => Task.FromResult<AvailableUpdate?>(Newer);
        public Func<IProgress<double>, CancellationToken, Task<string>> Download = (_, _) => Task.FromResult(@"C:\made-up\setup.exe");

        public Rig()
        {
            Window.Updates = new UpdateSource(_ => { Checks++; return Check(); }, (_, progress, stop) => Download(progress, stop),
                (setup, version) => Installed.Add($"{setup} {version}"), Pages.Add);
            Window.Show();
            Ui.Settle();
        }

        public MenuItem Item => Ui.Named<MenuItem>(Window, "UpdateMenuItem");
        public string Status => Ui.Named<TextBlock>(Window, "StatusText").Text;
        public void Choose() => Item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        public void CheckByItself() => typeof(MainWindow).GetMethod("CheckQuietlyAsync", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Window, null);
        public Window[] Dialogs => Application.Current.Windows.OfType<Window>().Where(w => w != Window && w.IsVisible).ToArray();

        /// <summary>Starts something and gives each window it opens, or each new thing an open one says, to the next step in turn.</summary>
        public void Flow(Action start, params Action<Window>[] steps)
        {
            Exception? failure = null;
            var next = 0;
            (Window, string)? done = null;
            var frame = new DispatcherFrame();
            var end = DateTime.UtcNow.AddSeconds(8);
            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(10) };
            timer.Tick += (_, _) =>
            {
                try
                {
                    if (failure is null && next < steps.Length && Dialogs.LastOrDefault(w => (w, HeadingOf(w)) != done) is { } window)
                    {
                        Ui.Settle();
                        done = (window, HeadingOf(window));
                        steps[next++](window);
                        return;
                    }
                    if (failure is null && next < steps.Length && DateTime.UtcNow > end)
                        throw new InvalidOperationException($"Window {next + 1} of {steps.Length} didn't open. Toasts: {string.Join(" | ", Toasts)}");
                }
                catch (Exception ex) { failure = ex; }
                if (failure is null && next < steps.Length) return;
                foreach (var left in Dialogs) left.Close();
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            start();
            Dispatcher.PushFrame(frame);
            Ui.Settle();
            if (failure is not null) throw new InvalidOperationException(failure.Message, failure);
            Assert.Empty(Toasts);
        }

        public IReadOnlyList<string> Toasts => Ui.Named<ToastHost>(Window, "Toasts").Texts.ToArray();
    }

    private static string HeadingOf(Window w) => Ui.All<TextBlock>(w).FirstOrDefault(t => t.FontSize == 21)?.Text ?? w.Title;
    private static Button[] Buttons(Window w) => Ui.All<Button>(w).Where(b => b.Content is string text && text.Length > 1).ToArray();
    private static Button ButtonOf(Window w, string text) => Buttons(w).Single(b => (string)b.Content == text);
    private static Action<Window> Pick(string button) => w => Press(ButtonOf(w, button));

    /// <summary>As a click does, so that Later and Close also close the window, which a raised Click event alone doesn't.</summary>
    private static void Press(Button button)
    {
        ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
        Ui.Settle();
    }

    /// <summary>The window's title, heading, text and buttons, and which button has the accent.</summary>
    private static void Shows(Window w, string title, string heading, string text, params string[] buttons)
    {
        var inButtons = Ui.All<Button>(w).SelectMany(b => Ui.All<TextBlock>(b)).ToHashSet();
        var texts = Ui.All<TextBlock>(w).Where(t => t.IsVisible && !inButtons.Contains(t)).Select(t => t.Text).ToArray();
        Assert.Equal(text == "" ? [title, heading] : [title, heading, text], texts);
        Assert.Equal(title, w.Title);
        var accent = Application.Current.FindResource("PrimaryButton");
        Assert.Equal(buttons, Buttons(w).Select(b => b.Content + (b.Style == accent ? " (accent)" : "")));
    }

    private static readonly string AvailableText =
        $"FrameGrabber 2099.01.02.1 is available. You have {Mine}.\n\nDownload the installer (52 MB) while you keep working. FrameGrabber will ask before closing to install it and reopen.";

    [Fact]
    public void A_newer_release_is_offered() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Flow(rig.Choose, w => Shows(w, "Update available", "A new version is available", AvailableText, "Release notes", "Later", "Download and install (accent)"));
        Assert.Equal("_Update to 2099.01.02.1…", rig.Item.Header);
        // Choosing the item again opens the same window.
        rig.Flow(rig.Choose, w => Assert.Equal("Update available", w.Title));
    });

    [Fact]
    public void Being_up_to_date_is_told_in_the_window() => ui.Run(() =>
    {
        var rig = new Rig { Check = () => Task.FromResult<AvailableUpdate?>(null) };
        rig.Flow(rig.Choose, w => Shows(w, "Check for Updates", "FrameGrabber is up to date", $"You have FrameGrabber {Mine}.", "Release notes", "Close"));
    });

    public static TheoryData<Exception, string> Failures => new()
    {
        { new HttpRequestException("No such host."), "GitHub couldn't be reached. Check the internet connection and try again." },
        { new HttpRequestException("x", null, HttpStatusCode.Forbidden), "GitHub is limiting how often this computer can ask. Try again in an hour, or see the releases at https://github.com/dgoldwas/FrameGrabber/releases." },
        { new HttpRequestException("x", null, HttpStatusCode.NotFound), "GitHub didn't find a FrameGrabber release. See https://github.com/dgoldwas/FrameGrabber/releases." },
        { new InvalidDataException("Release 9 has no installer."), "Release 9 has no installer. Try again later, or see the releases at https://github.com/dgoldwas/FrameGrabber/releases." },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void A_failed_check_is_told_in_the_window(Exception error, string text) => ui.Run(() =>
    {
        var rig = new Rig { Check = () => Task.FromException<AvailableUpdate?>(error) };
        rig.Flow(rig.Choose, w => Shows(w, "Check for Updates", "FrameGrabber couldn't check for updates", text, "Close"));
        Assert.True(rig.Item.IsEnabled);
    });

    [Fact]
    public void An_automatic_check_stays_quiet() => ui.Run(() =>
    {
        foreach (var check in new Func<Task<AvailableUpdate?>>[] { () => Task.FromResult<AvailableUpdate?>(null), () => Task.FromException<AvailableUpdate?>(new HttpRequestException("offline")), () => Task.FromResult<AvailableUpdate?>(Newer) })
        {
            var rig = new Rig { Check = check };
            var status = rig.Status;
            rig.CheckByItself();
            Ui.Settle();
            Assert.Empty(rig.Dialogs);
            Assert.Empty(rig.Toasts);
            Assert.Equal(status, rig.Status);
            rig.Window.Close();
        }
    });

    [Fact]
    public void A_check_started_during_an_automatic_one_gets_its_answer() => ui.Run(() =>
    {
        var answer = new TaskCompletionSource<AvailableUpdate?>();
        var rig = new Rig { Check = () => answer.Task };
        var status = rig.Status;
        rig.CheckByItself();
        rig.Choose();
        Assert.Equal((1, "Checking for updates…", false), (rig.Checks, rig.Status, rig.Item.IsEnabled));
        rig.Choose();
        rig.Flow(() => answer.SetResult(null), w => Assert.Equal("Check for Updates", w.Title));
        Assert.Equal((1, status, true), (rig.Checks, rig.Status, rig.Item.IsEnabled));
    });

    [Theory]
    [InlineData("Cancel")]
    [InlineData("escape")]
    [InlineData(null)]
    public void A_slow_check_shows_a_window_that_can_be_canceled_and_then_has_the_result(string? stop) => ui.Run(() =>
    {
        var answer = new TaskCompletionSource<AvailableUpdate?>();
        var rig = new Rig { Check = () => answer.Task };
        var status = rig.Status;
        Window? first = null;
        void Checking(Window w)
        {
            first = w;
            Shows(w, "Check for Updates", "Checking for updates…", "", "Cancel");
            Assert.True(Ui.All<ProgressBar>(w).Single().IsIndeterminate);
            if (stop is null) answer.SetResult(Newer);
            else if (stop == "escape") Ui.Press(w, Key.Escape);
            else Press(ButtonOf(w, stop));
        }
        if (stop is null)
            rig.Flow(rig.Choose, Checking, w =>
            {
                Assert.Same(first, w);
                Shows(w, "Update available", "A new version is available", AvailableText, "Release notes", "Later", "Download and install (accent)");
            });
        else
        {
            rig.Flow(rig.Choose, Checking);
            Assert.Empty(rig.Dialogs);
            Assert.Equal((status, true, "Check for _Updates…"), (rig.Status, rig.Item.IsEnabled, rig.Item.Header));
            // The next check asks again, rather than waiting for the one that was canceled.
            rig.Check = () => Task.FromResult<AvailableUpdate?>(null);
            rig.Flow(rig.Choose, w => Assert.Equal("FrameGrabber is up to date", HeadingOf(w)));
        }
    });

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void A_stray_key_does_not_install_when_the_update_becomes_ready(Key key) => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Flow(rig.Choose, Pick("Download and install"), w =>
        {
            var install = ButtonOf(w, "Install now");
            Assert.Same(ButtonOf(w, "Later"), FocusManager.GetFocusedElement(w));
            Assert.Equal((false, Application.Current.FindResource("PrimaryButton")), (install.IsDefault, (object)install.Style));
            Ui.Press(w, key);
            InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(rig.Window)!, 0, key) { RoutedEvent = Keyboard.KeyUpEvent });
            Ui.Settle();
        });
        Assert.Empty(rig.Installed);
        Assert.True(rig.Window.IsVisible);
    });

    [Fact]
    public void Installing_waits_for_a_running_export() => ui.Run(() =>
    {
        var rig = new Rig();
        void Count(int change) => typeof(MainWindow).GetMethod("CountExport", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(rig.Window, [change]);
        Count(1);
        rig.Flow(rig.Choose, Pick("Download and install"), w =>
        {
            Shows(w, "Update ready", "The update is ready", "FrameGrabber will close, install 2099.01.02.1 and reopen.\n\nAn export is still running. You can install the update when it is done.\n\nWindows will ask for permission.", "Later", "Install now (accent)");
            Assert.False(ButtonOf(w, "Install now").IsEnabled);
            Count(-1);
            Ui.Settle();
            Shows(w, "Update ready", "The update is ready", "FrameGrabber will close, install 2099.01.02.1 and reopen. Windows will ask for permission.", "Later", "Install now (accent)");
            Press(ButtonOf(w, "Install now"));
        });
        Assert.Single(rig.Installed);
    });

    [Fact]
    public void A_download_can_be_canceled() => ui.Run(() =>
    {
        var stopped = false;
        var rig = new Rig
        {
            Download = async (_, stop) => { try { await Task.Delay(-1, stop); } finally { stopped = true; } return ""; },
        };
        var status = rig.Status;
        rig.Flow(rig.Choose, Pick("Download and install"));
        // Close leaves it running.
        rig.Flow(rig.Choose, Pick("Close"));
        Assert.False(stopped);
        rig.Flow(rig.Choose, Pick("Cancel download"));
        Assert.True(stopped);
        Assert.Empty(rig.Dialogs);
        Assert.Equal((status, "_Update to 2099.01.02.1…"), (rig.Status, rig.Item.Header));
        rig.Flow(rig.Choose, w => Assert.Equal("A new version is available", HeadingOf(w)));
    });

    [Theory]
    [InlineData("Later")]
    [InlineData("escape")]
    [InlineData("close button")]
    public void Later_Esc_and_the_close_button_download_nothing(string how) => ui.Run(() =>
    {
        var downloads = 0;
        var rig = new Rig { Download = (_, _) => { downloads++; return Task.FromResult(""); } };
        rig.Flow(rig.Choose, w =>
        {
            if (how == "escape") Ui.Press(w, Key.Escape);
            else if (how == "Later") Press(ButtonOf(w, "Later"));
            else Press(Ui.All<Button>(w).Single(b => AutomationProperties.GetName(b) == "Close"));
            Assert.False(w.IsVisible);
        });
        Assert.Equal(0, downloads);
        // The offer stands.
        rig.Flow(rig.Choose, w => Assert.Equal("Update available", w.Title));
    });

    [Fact]
    public void A_second_check_keeps_the_one_window() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Flow(rig.Choose, w =>
        {
            rig.Choose();
            Ui.Settle();
            Assert.Same(w, Assert.Single(rig.Dialogs));
        });
        Assert.Equal(1, rig.Checks);
    });

    [Fact]
    public void Release_notes_open_and_the_window_stays() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Flow(rig.Choose, w => { Press(ButtonOf(w, "Release notes")); Assert.True(w.IsVisible); });
        rig.Check = () => Task.FromResult<AvailableUpdate?>(null);
        rig.CheckByItself();
        Ui.Settle();
        rig.Flow(rig.Choose, w => Press(ButtonOf(w, "Release notes")));
        Assert.Equal([Page, "https://github.com/dgoldwas/FrameGrabber/releases/latest"], rig.Pages);
    });

    [Fact]
    public void A_download_goes_on_quietly_and_then_asks_before_closing() => ui.Run(() =>
    {
        var file = new TaskCompletionSource<string>();
        IProgress<double>? progress = null;
        var rig = new Rig { Download = (p, _) => { progress = p; return file.Task; } };
        var closed = false;
        rig.Window.Closed += (_, _) => closed = true;
        rig.Flow(rig.Choose, Pick("Download and install"));
        progress!.Report(0.45);
        Ui.Settle();
        Assert.Empty(rig.Dialogs);
        Assert.Equal(($"Downloading update… {0.45:P0}", $"Downloading update… {0.45:P0}"), (rig.Status, rig.Item.Header));
        // An automatic check leaves the download alone. Asking shows how far it is, and that window then says it is ready.
        rig.CheckByItself();
        Assert.Equal(1, rig.Checks);
        Window? first = null;
        rig.Flow(rig.Choose,
            w =>
            {
                first = w;
                Shows(w, "Update available", "Downloading the update", "23 of 52 MB\n\nYou can keep working.", "Cancel download", "Close");
                progress.Report(0.5);
                Ui.Settle();
                Shows(w, "Update available", "Downloading the update", "26 of 52 MB\n\nYou can keep working.", "Cancel download", "Close");
                Assert.Equal((50.0, false), (Ui.All<ProgressBar>(w).Single().Value, Ui.All<ProgressBar>(w).Single().IsIndeterminate));
                file.SetResult(@"C:\made-up\setup.exe");
            },
            w =>
            {
                Assert.Same(first, w);
                Assert.False(Ui.All<ProgressBar>(w).Single().IsVisible);
                Shows(w, "Update ready", "The update is ready", "FrameGrabber will close, install 2099.01.02.1 and reopen. Windows will ask for permission.", "Later", "Install now (accent)");
                Press(ButtonOf(w, "Later"));
            });
        Assert.Empty(rig.Installed);
        Assert.False(closed);
        Assert.Equal("Restart to _update…", rig.Item.Header);

        rig.Flow(rig.Choose, Pick("Install now"));
        Assert.Equal([@"C:\made-up\setup.exe 2099.01.02.1"], rig.Installed);
        Assert.True(closed);
    });

    [Fact]
    public void A_changed_queue_is_asked_about_before_installing() => ui.Run(() =>
    {
        var rig = new Rig();
        ((System.Collections.IList)Ui.Named<ListBox>(rig.Window, "QueueList").ItemsSource).Add(new QueueItem("00:00:01.00"));
        rig.Flow(rig.Choose, Pick("Download and install"), w =>
        {
            Shows(w, "Update ready", "The update is ready", "FrameGrabber will close, install 2099.01.02.1 and reopen.\n\nThe frame queue has changes that aren't saved yet. FrameGrabber asks about them first.\n\nWindows will ask for permission.", "Later", "Install now (accent)");
            Press(ButtonOf(w, "Install now"));
        }, Pick("Cancel"));
        Assert.Empty(rig.Installed);
        Assert.True(rig.Window.IsVisible);
        rig.Flow(rig.Choose, Pick("Install now"), Pick("Don't save"));
        Assert.Single(rig.Installed);
        Assert.False(rig.Window.IsVisible);
    });

    [Fact]
    public void A_failed_download_or_start_is_told_in_the_window() => ui.Run(() =>
    {
        var rig = new Rig { Download = (_, _) => Task.FromException<string>(new InvalidDataException("The downloaded installer is damaged.")) };
        const string again = "choose Help › Update to 2099.01.02.1 to try again.";
        rig.Flow(rig.Choose, Pick("Download and install"),
            w => Shows(w, "Update available", "The update couldn't be downloaded", $"The downloaded installer is damaged, so it won't be used. To download it again, {again}", "Close"));
        rig.Download = (_, _) => Task.FromException<string>(new HttpRequestException("x"));
        rig.Flow(rig.Choose, Pick("Download and install"),
            w => Shows(w, "Update available", "The update couldn't be downloaded", $"The connection to GitHub failed. Check the internet connection, then {again}", "Close"));
        Assert.Equal("_Update to 2099.01.02.1…", rig.Item.Header);

        rig.Download = (_, _) => Task.FromResult(@"C:\made-up\setup.exe");
        rig.Window.Updates = rig.Window.Updates with { InstallAfterExit = (_, _) => throw new IOException("Access denied.") };
        rig.Flow(rig.Choose, Pick("Download and install"), Pick("Install now"),
            w => Shows(w, "Update ready", "The update couldn't be started", "Access denied.\n\nRun C:\\made-up\\setup.exe to install it.", "Close"));
        Assert.True(rig.Window.IsVisible);
    });

    [Fact]
    public void A_finished_download_waits_for_a_minimized_window() => ui.Run(() =>
    {
        var file = new TaskCompletionSource<string>();
        var rig = new Rig { Download = (_, _) => file.Task };
        rig.Flow(rig.Choose, Pick("Download and install"));
        rig.Window.WindowState = WindowState.Minimized;
        file.SetResult("setup");
        Ui.Settle();
        Assert.Empty(rig.Dialogs);
        rig.Flow(() => rig.Window.WindowState = WindowState.Normal, w => Assert.Equal("Update ready", w.Title));
    });

    [Theory]
    [InlineData("Dark", WindowState.Normal)]
    [InlineData("Light", WindowState.Maximized)]
    public void The_window_is_centered_and_usable_by_keyboard_and_screen_reader(string theme, WindowState state) => ui.Run(() =>
    {
        Theme.Apply(theme, "Butter");
        var rig = new Rig();
        rig.Window.WindowState = state;
        Ui.Settle();
        rig.Flow(rig.Choose, w =>
        {
            Assert.Same(rig.Window, w.Owner);
            Assert.True(AutomationProperties.GetIsDialog(w));
            static Point Middle(Window x) { var c = (FrameworkElement)x.Content; return c.PointToScreen(new Point(c.ActualWidth / 2, c.ActualHeight / 2)); }
            var off = Middle(w) - Middle(rig.Window);
            Assert.True(Math.Abs(off.X) < 4 && Math.Abs(off.Y) < 4, $"off by {off}");
            Assert.Same(ButtonOf(w, "Download and install"), FocusManager.GetFocusedElement(w));
            var heading = Ui.All<TextBlock>(w).Single(t => t.Text == "A new version is available");
            Assert.Equal(AutomationHeadingLevel.Level1, AutomationProperties.GetHeadingLevel(heading));
            // The three buttons stand on one row that ends at the right margin.
            var ends = Buttons(w).Select(b => b.TranslatePoint(new Point(b.ActualWidth, 0), w)).ToArray();
            Assert.Single(ends.Select(p => Math.Round(p.Y)).Distinct());
            Assert.Equal(((FrameworkElement)w.Content).ActualWidth - 24, ends[^1].X, 1.0);
        });
    });
}
