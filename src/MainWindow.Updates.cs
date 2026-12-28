using System.Windows;
using System.Windows.Threading;

namespace FrameGrabber;

// Help offers a manual check and changes to "Update to …" when a release is available, with a dot on Help to point at it.
public partial class MainWindow
{
    private readonly DispatcherTimer updateTimer = new() { Interval = TimeSpan.FromHours(6) };
    private readonly CancellationTokenSource updateLifetime = new();
    private AvailableUpdate? availableUpdate;
    // The installer is waiting for FrameGrabber to close, so closing asks nothing more about the queue.
    private bool updateStarted;
    private bool updateBusy;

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
                ShowNews($"{result["failed: ".Length..]}\n\nCheck for updates to try again.", "The last update didn't install", warning: true);
            else if (result.StartsWith("installed", StringComparison.OrdinalIgnoreCase))
                ShowNews($"Updated to FrameGrabber {UpdateService.CurrentVersion}.");
        }

        if (AppPaths.IsThrowaway) return;
        updateTimer.Tick += async (_, _) => await CheckForUpdateAsync(manual: false);
        updateTimer.Start();
        // Let the window open first; the check is a single small request.
        _ = Task.Delay(TimeSpan.FromSeconds(5), updateLifetime.Token).ContinueWith(
            _ => Dispatcher.InvokeAsync(async () => await CheckForUpdateAsync(manual: false)),
            TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    private void ShowVersion()
    {
        AboutMenuItem.InputGestureText = UpdateService.CurrentVersion;
        if (availableUpdate is { } found)
        {
            UpdateMenuItem.Header = $"_Update to {found.Version}…";
            UpdateMenuItem.ToolTip = $"FrameGrabber {found.Version} is available (you have {UpdateService.CurrentVersion}).";
            HelpMenu.Tag = "dot";
        }
        else
        {
            UpdateMenuItem.Header = "Check for _updates";
            UpdateMenuItem.ToolTip = null;
            HelpMenu.Tag = null;
        }
    }

    private async void UpdateMenuItem_Click(object s, RoutedEventArgs e)
    {
        if (updateBusy) return;
        if (availableUpdate is null) await CheckForUpdateAsync(manual: true);
        else await InstallUpdateAsync();
    }

    private async Task CheckForUpdateAsync(bool manual)
    {
        if (updateBusy || updateStarted) return;
        updateBusy = true;
        if (manual) ShowProgress("Checking for updates…");
        try
        {
            availableUpdate = await UpdateService.CheckAsync(updateLifetime.Token);
            ShowVersion();
            if (manual && availableUpdate is null)
                ShowNews($"FrameGrabber is up to date (version {UpdateService.CurrentVersion}).");
        }
        catch (OperationCanceledException) when (updateLifetime.IsCancellationRequested) { }
        catch (Exception ex)
        {
            // Offline or GitHub unavailable: automatic checks try again later.
            if (manual) ShowNews(ex.Message, "Couldn't check for updates", warning: true);
            return;
        }
        finally
        {
            updateBusy = false;
            if (manual) EndProgress();
        }

        if (manual && availableUpdate is not null) await InstallUpdateAsync();
    }

    private async Task InstallUpdateAsync()
    {
        if (availableUpdate is not { } update || updateBusy) return;
        var size = update.Size > 0 ? $" ({update.Size / 1048576.0:N0} MB)" : "";
        var answer = Dialogs.Choose(this, "Update FrameGrabber",
            $"FrameGrabber {update.Version} is available. You have {UpdateService.CurrentVersion}.\n\nDownload it{size} and install it now? FrameGrabber will close, Windows will ask for permission to install, and FrameGrabber will open again when the update is done. FrameGrabber offers to save a changed frame queue first.",
            "Download and install");
        // Asked now rather than as the window closes, so the download isn't wasted on a Cancel.
        if (answer != 0 || !ConfirmDiscard()) return;

        updateBusy = true;
        UpdateMenuItem.IsEnabled = false;
        try
        {
            var progress = new Progress<double>(p => { if (updateBusy) ShowProgress($"Downloading FrameGrabber {update.Version}… {p:P0}"); });
            var setup = await UpdateService.DownloadAsync(update, progress, updateLifetime.Token);
            // Preferences may have been opened during the download.
            if (!FinishPreferences())
            {
                ShowNews($"FrameGrabber {update.Version} wasn't installed. Help › Update to {update.Version} offers it again.");
                return;
            }
            try
            {
                // The helper waits for this window to be gone before it runs the installer.
                UpdateService.LaunchInstallerAfterExit(setup, update.Version);
            }
            catch (Exception ex)
            {
                ShowNews($"{ex.Message}\n\nRun {setup} to install it.", "The update couldn't be started", warning: true);
                return;
            }
            updateStarted = true;
            Close();
        }
        catch (OperationCanceledException) when (updateLifetime.IsCancellationRequested) { }
        catch (Exception ex)
        {
            ShowNews(ex.Message, "The update couldn't be downloaded", warning: true);
        }
        finally
        {
            updateBusy = false;
            UpdateMenuItem.IsEnabled = true;
            EndProgress();
        }
    }
}
