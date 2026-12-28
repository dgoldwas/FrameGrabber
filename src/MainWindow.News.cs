using System.Windows;

namespace FrameGrabber;

// What the window tells the user. The status bar says how things stand and how work is getting on; news of what was just done, or
// couldn't be, goes in a toast. A frame going into the queue stays in the status bar: the queue shows it, and a toast would cover
// Export all.
public partial class MainWindow
{
    private const string Welcome = "Drop a video anywhere, or choose File › Open video.";
    private const string TimecodeHelp = "Use HH:MM:SS.frames, or a number of seconds.";

    // The status to go back to when the work in progress ends.
    private string standing = "";

    private void ShowStatus(string text) => StatusText.Text = standing = text;

    private void ShowProgress(string text) => StatusText.Text = text;

    private void EndProgress() => StatusText.Text = standing;

    /// <summary>News over the bottom right corner. A warning stays until it is closed.</summary>
    private void ShowNews(string text, string? title = null, bool warning = false) => Toasts.Show(text, title, warning);

    /// <summary>Says under the Jump to box that what is in it can't be used, or takes that back.</summary>
    private void ShowJumpProblem(bool show)
    {
        TimeInput.Tag = show ? "error" : null;
        JumpProblem.Text = show ? TimecodeHelp : "";
        JumpProblem.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }
}
