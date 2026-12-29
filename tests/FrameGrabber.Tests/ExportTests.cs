using System.Diagnostics;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Threading;

namespace FrameGrabber.Tests;

/// <summary>Real exports from a two-second test video made with FFmpeg, whose very end has no frame.</summary>
[Collection("ui")]
public sealed class ExportTests(Ui ui)
{
    private const string LastFrame = "00:00:01.23", End = "00:00:02.00", NoPicture = "There is no picture at " + End;

    private static readonly Lazy<string> Clip = new(() =>
    {
        Directory.CreateDirectory(AppPaths.Data);
        var path = Path.Combine(AppPaths.Data, "clip.mp4");
        var start = new ProcessStartInfo("ffmpeg") { UseShellExecute = false, CreateNoWindow = true };
        foreach (var arg in new[] { "-v", "error", "-y", "-f", "lavfi", "-i", "testsrc=d=2:r=24:s=320x240", "-pix_fmt", "yuv420p", path }) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
        return path;
    });

    /// <summary>A main window with the test video open, exporting to a folder of its own.</summary>
    private sealed class Rig
    {
        public readonly MainWindow Window = new();
        public readonly string Folder = Path.Combine(AppPaths.Exports, Guid.NewGuid().ToString("N"));

        public Rig()
        {
            Window.Show();
            Call("SetExportFolder", Folder);
            Wait((Task)Call("OpenVideo", Clip.Value)!);
            Directory.CreateDirectory(Folder);
        }

        public object? Call(string method, params object[] args) =>
            typeof(MainWindow).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Window, args);

        public void GoTo(string timecode)
        {
            Ui.Named<TextBox>(Window, "TimeInput").Text = timecode;
            Wait((Task)Call("SeekFromInput")!);
        }

        /// <summary>Runs an export command to its end and returns what it said.</summary>
        public string Export(System.Windows.Input.RoutedCommand command)
        {
            var toasts = Ui.Named<ToastHost>(Window, "Toasts");
            toasts.Clear();
            var running = typeof(MainWindow).GetField("exportsRunning", BindingFlags.NonPublic | BindingFlags.Instance)!;
            command.Execute(null, Window);
            Until(() => (int)running.GetValue(Window)! == 0);
            return Assert.Single(toasts.Texts);
        }

        public void Queue(params string[] timecodes)
        {
            var queue = (System.Collections.ObjectModel.ObservableCollection<QueueItem>)Ui.Named<ListBox>(Window, "QueueList").ItemsSource;
            queue.Clear();
            foreach (var timecode in timecodes) queue.Add(new QueueItem(timecode));
            Call("MarkQueueSaved");
            Ui.Settle();
        }

        public string[] Files => Directory.GetFiles(Folder).Select(f => Path.GetFileName(f)!).Order().ToArray();
        public string PathOf(string timecode) => Path.Combine(Folder, NameOf(timecode));
        public static string NameOf(string timecode) => $"clip-{timecode.Replace(':', '-')}.png";
    }

    private static void Wait(Task task)
    {
        Until(() => task.IsCompleted);
        task.GetAwaiter().GetResult();
    }

    private static void Until(Func<bool> done)
    {
        var frame = new DispatcherFrame();
        var end = DateTime.UtcNow.AddSeconds(20);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
        timer.Tick += (_, _) => { if (done() || DateTime.UtcNow > end) { timer.Stop(); frame.Continue = false; } };
        timer.Start();
        Dispatcher.PushFrame(frame);
        Assert.True(done(), "It took too long.");
    }

    [Fact]
    public void The_last_frame_is_saved() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.GoTo(LastFrame);
        Assert.Equal($"Exported {Rig.NameOf(LastFrame)}", rig.Export(FrameCommands.ExportFrame));
        Assert.Equal([Rig.NameOf(LastFrame)], rig.Files);
        Assert.True(new FileInfo(rig.PathOf(LastFrame)).Length > 0);
    });

    [Fact]
    public void Exporting_where_there_is_no_frame_says_so() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.GoTo(End);
        Assert.Contains("Step back a frame", Ui.Named<TextBlock>(rig.Window, "StatusText").Text);
        var said = rig.Export(FrameCommands.ExportFrame);
        Assert.StartsWith(NoPicture, said);
        Assert.Contains("Step back a frame", said);
        Assert.Empty(rig.Files);
    });

    [Fact]
    public void An_older_picture_with_that_name_is_not_taken_for_a_new_one() => ui.Run(() =>
    {
        var rig = new Rig();
        File.WriteAllText(rig.PathOf(End), "older");
        rig.GoTo(End);
        Assert.StartsWith(NoPicture, rig.Export(FrameCommands.ExportFrame));
        rig.Queue(End);
        Assert.Contains(NoPicture, rig.Export(FrameCommands.ExportAll));
        Assert.Equal("older", File.ReadAllText(rig.PathOf(End)));
        // A frame that is there does replace it.
        File.WriteAllText(rig.PathOf(LastFrame), "older");
        rig.GoTo(LastFrame);
        rig.Export(FrameCommands.ExportFrame);
        Assert.True(new FileInfo(rig.PathOf(LastFrame)).Length > 100);
        Assert.Equal(2, rig.Files.Length);
    });

    [Fact]
    public void Export_all_saves_the_rest_and_names_the_frame_that_is_missing() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Queue("00:00:01.00", End, "00:00:00.00");
        var said = rig.Export(FrameCommands.ExportAll);
        Assert.StartsWith("Exported 2 of 3 queued frames.", said);
        Assert.Contains(NoPicture, said);
        Assert.Contains("Step back a frame", said);
        Assert.Equal([Rig.NameOf("00:00:00.00"), Rig.NameOf("00:00:01.00")], rig.Files);
    });

    [Fact]
    public void Export_all_never_reports_success_with_nothing_saved() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Queue(End);
        Assert.StartsWith(NoPicture, rig.Export(FrameCommands.ExportAll));
        rig.Queue("not a timecode");
        Assert.DoesNotContain("Exported", rig.Export(FrameCommands.ExportAll));
        Assert.Empty(rig.Files);
    });

    [Fact]
    public void Export_all_with_every_frame_there_reports_them_all() => ui.Run(() =>
    {
        var rig = new Rig();
        rig.Queue("00:00:00.00", LastFrame);
        Assert.Equal("Exported 2 queued frames", rig.Export(FrameCommands.ExportAll));
        Assert.Equal(2, rig.Files.Length);
    });
}
