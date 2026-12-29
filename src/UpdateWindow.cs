using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace FrameGrabber;

/// <summary>
/// What the update window says, with the same words in every Warm Butter app. Of the buttons, Extra leaves the window open
/// unless it closes it, Dismiss is also what Esc and the close button mean, and Accept has the accent and runs once the window
/// is gone. A Progress below zero means under way with no known end.
/// </summary>
public sealed record UpdateState(string Title, string Heading, string Body, string Dismiss)
{
    public Action? OnDismiss { get; init; }
    public string? Extra { get; init; }
    public string? ExtraHint { get; init; }
    public Action<UpdateWindow>? OnExtra { get; init; }
    public string? Accept { get; init; }
    public Action? OnAccept { get; init; }
    public double? Progress { get; init; }
    /// <summary>The accent button is off for now.</summary>
    public bool AcceptWaits { get; init; }
    /// <summary>This can open by itself while the user types, so Enter and Space mean Dismiss until another button is chosen.</summary>
    public bool StartsOnDismiss { get; init; }

    private const string CheckTitle = "Check for Updates", AvailableTitle = "Update available", ReadyTitle = "Update ready";

    public static UpdateState Checking(Action cancel) =>
        new(CheckTitle, "Checking for updates…", "", "Cancel") { Progress = -1, OnDismiss = cancel };

    public static UpdateState UpToDate(Action<string>? openPage) =>
        new UpdateState(CheckTitle, "FrameGrabber is up to date", $"You have FrameGrabber {UpdateService.CurrentVersion}.", "Close")
            .WithNotes(UpdateService.LatestReleasePage, openPage);

    public static UpdateState CheckFailed(string reason) =>
        new(CheckTitle, "FrameGrabber couldn't check for updates", reason, "Close");

    public static UpdateState Available(AvailableUpdate update, Action<string>? openPage, Action download)
    {
        var size = update.Size > 0 ? $" ({Megabytes(update.Size)} MB)" : "";
        var state = new UpdateState(AvailableTitle, "A new version is available",
            $"FrameGrabber {update.Version} is available. You have {UpdateService.CurrentVersion}.\n\nDownload the installer{size} while you keep working. FrameGrabber will ask before closing to install it and reopen.",
            "Later") { Accept = "Download and install", OnAccept = download };
        return IsGitHub(update.ReleaseUrl) ? state.WithNotes(update.ReleaseUrl, openPage) : state;
    }

    public static UpdateState Downloading(AvailableUpdate update, double done, Action cancel) =>
        new(AvailableTitle, "Downloading the update", DownloadText(update, done), "Close")
        {
            Progress = done, Extra = "Cancel download", OnExtra = window => { window.Close(); cancel(); },
        };

    public static string DownloadText(AvailableUpdate update, double done) =>
        (update.Size > 0 ? $"{Megabytes(update.Size * done)} of {Megabytes(update.Size)} MB" : $"{done:P0}") + "\n\nYou can keep working.";

    public static UpdateState DownloadFailed(string reason) =>
        new(AvailableTitle, "The update couldn't be downloaded", reason, "Close");

    public static UpdateState Ready(string version, bool queueUnsaved, bool exporting, Action install)
    {
        const string permission = "Windows will ask for permission.";
        var body = $"FrameGrabber will close, install {version} and reopen.";
        if (queueUnsaved) body += "\n\nThe frame queue has changes that aren't saved yet. FrameGrabber asks about them first.";
        if (exporting) body += "\n\nAn export is still running. You can install the update when it is done.";
        body += (queueUnsaved || exporting ? "\n\n" : " ") + permission;
        return new(ReadyTitle, "The update is ready", body, "Later") { Accept = "Install now", OnAccept = install, AcceptWaits = exporting, StartsOnDismiss = true };
    }

    public static UpdateState StartFailed(string reason, string setup) =>
        new(ReadyTitle, "The update couldn't be started", $"{reason}\n\nRun {setup} to install it.", "Close");

    private UpdateState WithNotes(string page, Action<string>? openPage) => this with
    {
        Extra = "Release notes",
        ExtraHint = "Open the release notes in your browser",
        OnExtra = window =>
        {
            try { (openPage ?? OpenInBrowser)(page); }
            catch (Exception ex) { window.Say($"{Body}\n\nCould not open the release notes: {ex.Message}"); }
        },
    };

    private static string Megabytes(double bytes) => $"{bytes / 1048576.0:N0}";

    private static bool IsGitHub(string page) =>
        Uri.TryCreate(page, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase);

    private static void OpenInBrowser(string page) => Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
}

/// <summary>
/// The window for everything about updates that the user asked for, with WB Tunes' look: a title row, a large heading, the text,
/// and the buttons at the bottom right. <see cref="Present"/> changes what an open one says.
/// </summary>
public sealed class UpdateWindow : Window
{
    private const double TitleHeight = 36;

    private readonly TextBlock title = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock heading = new() { FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
    private readonly ProgressBar bar = new() { Margin = new Thickness(0, 4, 0, 12) };
    private readonly TextBlock text = new() { TextWrapping = TextWrapping.Wrap };
    private readonly WrapPanel buttons = new() { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
    private UpdateState state;

    public bool IsReady => state.StartsOnDismiss;

    /// <summary>What the accent button does, once it has been chosen and the window has closed.</summary>
    public Action? Accepted { get; private set; }

    public UpdateWindow(Window owner, UpdateState first)
    {
        state = first;
        Owner = owner;
        Icon = new BitmapImage(new Uri("pack://application:,,,/FrameGrabber;component/assets/FrameGrabber.ico"));
        Style = (Style)Application.Current.FindResource("ThemedWindow");
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        // Screen readers read a dialog's text when it opens, not only the button that has the focus.
        AutomationProperties.SetIsDialog(this, true);
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level1);
        AutomationProperties.SetLiveSetting(heading, AutomationLiveSetting.Assertive);
        AutomationProperties.SetLabeledBy(bar, heading);
        text.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");

        var icon = new Image { Source = Icon, Width = 16, Height = 16, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
        var close = new Button { Content = "\uE8BB", Height = TitleHeight, Style = (Style)Application.Current.FindResource("CloseCaptionButton"), ToolTip = "Close" };
        AutomationProperties.SetName(close, "Close");
        WindowChrome.SetIsHitTestVisibleInChrome(close, true);
        DockPanel.SetDock(close, Dock.Right);

        var root = new StackPanel
        {
            Children =
            {
                new DockPanel { Height = TitleHeight, Children = { close, icon, title } },
                new StackPanel { Margin = new Thickness(24, 20, 24, 24), Children = { heading, bar, text, buttons } },
            },
        };
        root.SetResourceReference(Panel.BackgroundProperty, "DialogBrush");
        Content = root;
        WindowFrame.Attach(this, root, null, null, close, TitleHeight);
        // Its height changes with what it says, and as it opens, when it loses the standard frame. It stays centered.
        SizeChanged += (_, e) =>
        {
            if (e.PreviousSize.Height > 0) Top += (e.PreviousSize.Height - e.NewSize.Height) / 2;
        };
        Closed += (_, _) => { if (Accepted is null) state.OnDismiss?.Invoke(); };

        Present(first);
    }

    public void Present(UpdateState next)
    {
        state = next;
        Title = title.Text = next.Title;
        heading.Text = next.Heading;
        Say(next.Body);
        bar.Visibility = next.Progress is null ? Visibility.Collapsed : Visibility.Visible;
        bar.IsIndeterminate = next.Progress < 0;
        bar.Value = Math.Max(0, next.Progress ?? 0) * 100;

        buttons.Children.Clear();
        Button Add(string label, Action? click = null)
        {
            var button = new Button { Content = label, Margin = new Thickness(buttons.Children.Count > 0 ? 8 : 0, 0, 0, 0) };
            if (click is not null) button.Click += (_, _) => click();
            buttons.Children.Add(button);
            return button;
        }

        if (next.Extra is { } extra) Add(extra, () => next.OnExtra?.Invoke(this)).ToolTip = next.ExtraHint;
        var main = Add(next.Dismiss);
        main.IsCancel = true;
        if (next.Accept is not null)
        {
            var accept = Add(next.Accept, () => { Accepted = next.OnAccept; Close(); });
            accept.Style = (Style)Application.Current.FindResource("PrimaryButton");
            accept.IsEnabled = !next.AcceptWaits;
            if (!next.StartsOnDismiss)
            {
                accept.IsDefault = true;
                main = accept;
            }
        }

        if (IsLoaded)
        {
            main.Focus();
            (UIElementAutomationPeer.FromElement(heading) ?? UIElementAutomationPeer.CreatePeerForElement(heading))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        else FocusWhenLoaded(main);
    }

    /// <summary>Moves the bar, if the window is showing a download.</summary>
    public void ShowProgress(double done, string words)
    {
        if (state.Progress is not >= 0) return;
        bar.Value = done * 100;
        Say(words);
    }

    public void Say(string words)
    {
        text.Text = words;
        text.Visibility = words.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FocusWhenLoaded(Button main)
    {
        void Once(object s, RoutedEventArgs e) { Loaded -= Once; main.Focus(); }
        Loaded += Once;
    }
}
