using System.Reflection;
using System.Windows;

namespace FrameGrabber;

public partial class App : System.Windows.Application
{
    /// <summary>
    /// True when something other than FrameGrabber.exe, such as the tests, uses these windows. Then the app itself refuses to
    /// start, nothing is offered to be installed, updates aren't checked for, and the user's own folders are out of reach.
    /// </summary>
    public static readonly bool Hosted = IsHosted(Assembly.GetEntryAssembly());

    /// <param name="entry">The program that was started. For FrameGrabber.exe it is this assembly, however it was started.</param>
    public static bool IsHosted(Assembly? entry) => entry != typeof(App).Assembly;

    public static AppSettings Settings { get; private set; } = new();

    public App()
    {
        if (Hosted) throw new InvalidOperationException("Only FrameGrabber.exe can start FrameGrabber.");
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Settings = AppSettings.Load();
        // The brushes must exist before the first window resolves them.
        Theme.Apply(Settings.Theme, Settings.Accent);
        new MainWindow().Show();
    }
}
