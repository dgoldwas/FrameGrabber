using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Threading;

namespace FrameGrabber;

/// <summary>What the update flow uses to look for, fetch and install a release. The tests put a made-up one in its place.</summary>
public sealed record UpdateSource(
    Func<CancellationToken, Task<AvailableUpdate?>> Check,
    Func<AvailableUpdate, IProgress<double>, CancellationToken, Task<string>> Download,
    Action<string, string> InstallAfterExit,
    Action<string>? OpenPage = null)
{
    public static UpdateSource GitHub { get; } = new(UpdateService.CheckAsync, UpdateService.DownloadAsync, UpdateService.LaunchInstallerAfterExit);
}

// Help offers a manual check and changes to "Update to …" when a release is available, with a dot on Help to point at it. What
// comes of a check the user starts, and of a download, shows in the UpdateWindow.
public partial class MainWindow
{
    private readonly DispatcherTimer updateTimer = new() { Interval = TimeSpan.FromHours(6) };
    private readonly CancellationTokenSource updateLifetime = new();
    private AvailableUpdate? availableUpdate;
    // A check under way, so that one the user starts meanwhile waits for its answer instead of asking twice.
    private (Task<AvailableUpdate?> Answer, CancellationTokenSource Stop)? updateCheck;
    private bool userIsChecking;
    // The download under way, how far it is and what stops it.
    private CancellationTokenSource? updateDownload;
    private double updateDownloaded;
    // The installer that has been downloaded and waits for the user to agree to close FrameGrabber.
    private string? pendingSetup;
    // The installer is waiting for FrameGrabber to close, so closing asks nothing more about the queue.
    private bool updateStarted;
    private int exportsRunning;
    private UpdateWindow? updateWindow;

    public UpdateSource Updates { get; set; } = UpdateSource.GitHub;

    private void StartUpdateChecks()
    {
        ShowVersion();
        Closed += (_, _) =>
        {
            updateTimer.Stop();
            updateLifetime.Cancel();
        };
        if (App.Hosted) return;
        if (UpdateService.TakeLastResult() is { } result)
        {
            if (result.StartsWith("failed", StringComparison.OrdinalIgnoreCase))
                ShowNews($"{result["failed: ".Length..]}\n\nChoose Help › Check for Updates… to try again.", "The last update didn't install", warning: true);
            else if (result.StartsWith("installed", StringComparison.OrdinalIgnoreCase))
                ShowNews($"Updated to FrameGrabber {UpdateService.CurrentVersion}.");
        }

        if (AppPaths.IsThrowaway) return;
        updateTimer.Tick += async (_, _) => await CheckQuietlyAsync();
        updateTimer.Start();
        // Let the window open first; the check is a single small request.
        _ = Task.Delay(TimeSpan.FromSeconds(5), updateLifetime.Token).ContinueWith(
            _ => Dispatcher.InvokeAsync(async () => await CheckQuietlyAsync()),
            TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    private void ShowVersion()
    {
        AboutMenuItem.InputGestureText = UpdateService.CurrentVersion;
        if (availableUpdate is { } found)
        {
            UpdateMenuItem.Header = pendingSetup is null ? $"_Update to {found.Version}…" : "Restart to _update…";
            UpdateMenuItem.ToolTip = pendingSetup is null
                ? $"FrameGrabber {found.Version} is available (you have {UpdateService.CurrentVersion})."
                : $"FrameGrabber {found.Version} is downloaded. Click to install it.";
            HelpMenu.Tag = "dot";
        }
        else
        {
            UpdateMenuItem.Header = "Check for _Updates…";
            UpdateMenuItem.ToolTip = null;
            HelpMenu.Tag = null;
        }
    }

    private async void UpdateMenuItem_Click(object s, RoutedEventArgs e)
    {
        if (updateWindow is not null) updateWindow.Activate();
        else if (updateDownload is { } download) Tell(UpdateState.Downloading(availableUpdate!, updateDownloaded, download.Cancel));
        else if (pendingSetup is not null) OfferInstall();
        else if (availableUpdate is { } update) Offer(update);
        else await CheckForUserAsync();
    }

    /// <summary>Shows this in the update window: the open one if there is one, so there is never a second.</summary>
    private void Tell(UpdateState state)
    {
        if (updateWindow is { } open)
        {
            open.Present(state);
            open.Activate();
            return;
        }
        var window = updateWindow = new UpdateWindow(this, state);
        try { window.ShowDialog(); }
        finally { updateWindow = null; }
        window.Accepted?.Invoke();
    }

    private bool UpdateUnderWay => updateDownload is not null || pendingSetup is not null || updateStarted;

    /// <summary>Asks for the latest release, or waits for the answer if that has already been asked, and notes what it is.</summary>
    private async Task RefreshUpdateAsync()
    {
        if (updateCheck is null)
        {
            var stop = CancellationTokenSource.CreateLinkedTokenSource(updateLifetime.Token);
            updateCheck = (Updates.Check(stop.Token), stop);
        }
        var check = updateCheck.Value;
        try
        {
            var found = await check.Answer.WaitAsync(check.Stop.Token);
            // The user may have agreed to a download while an automatic check was under way.
            if (UpdateUnderWay) return;
            availableUpdate = found;
            ShowVersion();
        }
        finally
        {
            if (updateCheck == check) updateCheck = null;
        }
    }

    /// <summary>The check FrameGrabber does by itself. It only changes the Help menu; offline, it tries again later.</summary>
    private async Task CheckQuietlyAsync()
    {
        if (UpdateUnderWay) return;
        try { await RefreshUpdateAsync(); }
        catch (Exception) { }
    }

    private async Task CheckForUserAsync()
    {
        if (userIsChecking || UpdateUnderWay) return;
        userIsChecking = true;
        UpdateMenuItem.IsEnabled = false;
        ShowProgress("Checking for updates…");
        var canceled = false;
        UpdateState? problem = null;
        try
        {
            var refresh = RefreshUpdateAsync();
            // Most answers come at once; only a slow one is worth a window of its own.
            if (await Task.WhenAny(refresh, Task.Delay(500)) != refresh)
                _ = Dispatcher.InvokeAsync(() =>
                {
                    if (!refresh.IsCompleted && !updateLifetime.IsCancellationRequested && WindowState != WindowState.Minimized)
                        Tell(UpdateState.Checking(() => { canceled = true; updateCheck?.Stop.Cancel(); updateCheck = null; }));
                });
            await refresh;
        }
        catch (Exception ex) { problem = UpdateState.CheckFailed(DescribeCheckFailure(ex)); }
        finally
        {
            userIsChecking = false;
            UpdateMenuItem.IsEnabled = true;
            EndProgress();
        }

        await RestoredAsync();
        if (canceled || updateLifetime.IsCancellationRequested) return;
        if (problem is not null) Tell(problem);
        else if (availableUpdate is { } update) Offer(update);
        else Tell(UpdateState.UpToDate(Updates.OpenPage));
    }

    /// <summary>Says why GitHub didn't answer in words a user can act on.</summary>
    private static string DescribeCheckFailure(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests } =>
            $"GitHub is limiting how often this computer can ask. Try again in an hour, or see the releases at {UpdateService.ReleasesPage}.",
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } =>
            $"GitHub didn't find a FrameGrabber release. See {UpdateService.ReleasesPage}.",
        HttpRequestException or OperationCanceledException => "GitHub couldn't be reached. Check the internet connection and try again.",
        _ => $"{ex.Message} Try again later, or see the releases at {UpdateService.ReleasesPage}.",
    };

    private static string DescribeDownloadFailure(Exception ex, string version)
    {
        var again = $"choose Help › Update to {version} to try again.";
        return ex switch
        {
            InvalidDataException => $"The downloaded installer is damaged, so it won't be used. To download it again, {again}",
            HttpRequestException or HttpIOException or OperationCanceledException or IOException { InnerException: SocketException } =>
                $"The connection to GitHub failed. Check the internet connection, then {again}",
            _ => $"{ex.Message}\n\nWhen that is put right, {again}",
        };
    }

    private void Offer(AvailableUpdate update) =>
        Tell(UpdateState.Available(update, Updates.OpenPage, async () => await DownloadAsync(update)));

    /// <summary>Downloads the installer while the user keeps working, then asks before closing to install it.</summary>
    private async Task DownloadAsync(AvailableUpdate update)
    {
        if (UpdateUnderWay) return;
        // An automatic check may have changed it while the window was open.
        availableUpdate = update;
        var download = updateDownload = CancellationTokenSource.CreateLinkedTokenSource(updateLifetime.Token);
        string? problem = null;
        void Report(double done)
        {
            if (updateDownload != download) return;
            updateDownloaded = done;
            UpdateMenuItem.Header = $"Downloading update… {done:P0}";
            ShowProgress($"Downloading update… {done:P0}");
            updateWindow?.ShowProgress(done, UpdateState.DownloadText(update, done));
        }
        try
        {
            Report(0);
            UpdateMenuItem.ToolTip = null;
            var setup = await Updates.Download(update, new Progress<double>(Report), download.Token);
            if (!download.IsCancellationRequested) pendingSetup = setup;
        }
        catch (Exception) when (download.IsCancellationRequested) { }
        catch (Exception ex) { problem = DescribeDownloadFailure(ex, update.Version); }
        finally
        {
            updateDownload = null;
            ShowVersion();
            EndProgress();
        }

        // A window can't open over a minimized one; it waits until FrameGrabber is back.
        await RestoredAsync();
        if (download.IsCancellationRequested) return;
        if (problem is not null) Tell(UpdateState.DownloadFailed(problem));
        else OfferInstall();
    }

    private Task RestoredAsync()
    {
        if (WindowState != WindowState.Minimized) return Task.CompletedTask;
        var restored = new TaskCompletionSource();
        void Changed(object? s, EventArgs e)
        {
            if (WindowState == WindowState.Minimized) return;
            StateChanged -= Changed;
            restored.TrySetResult();
        }
        StateChanged += Changed;
        return restored.Task;
    }

    private void OfferInstall()
    {
        if (!updateStarted && pendingSetup is { } setup && availableUpdate is { } update)
            Tell(UpdateState.Ready(update.Version, QueueUnsaved, exportsRunning > 0, () => Install(setup, update.Version)));
    }

    /// <summary>Counts an export in or out. Closing for an update would cut one short, so Install now waits for them.</summary>
    private void CountExport(int change)
    {
        exportsRunning += change;
        if (updateWindow is { IsReady: true }) OfferInstall();
    }

    private void Install(string setup, string version)
    {
        // Preferences may have been opened during the download, and the queue changed. Staying keeps the update for later.
        if (!FinishPreferences() || !ConfirmDiscard()) return;
        try
        {
            // The helper waits for this window to be gone before it runs the installer.
            Updates.InstallAfterExit(setup, version);
        }
        catch (Exception ex)
        {
            Tell(UpdateState.StartFailed(ex.Message, setup));
            return;
        }
        updateStarted = true;
        Close();
    }
}
