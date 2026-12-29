using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FrameGrabber.Tests;

internal static class ThrowawayFolder
{
    /// <summary>Every file this test run writes goes in a throwaway folder. Without it AppPaths refuses, since a test hosts the app.</summary>
    [ModuleInitializer]
    internal static void Use() =>
        Environment.SetEnvironmentVariable(AppPaths.Variable, Path.Combine(Path.GetTempPath(), "framegrabber-tests", Guid.NewGuid().ToString("N")));
}

/// <summary>
/// One thread with FrameGrabber's styles on it, on a desktop nobody sees, for tests that open its windows. It has a plain WPF Application: FrameGrabber's
/// own App class is never created, since that is what starts FrameGrabber.
/// </summary>
public sealed class Ui : IDisposable
{
    private readonly Dispatcher dispatcher;

    public Ui()
    {
        foreach (var folder in new[] { AppPaths.Data, AppPaths.Updates, AppPaths.Exports }) Assert.False(AppPaths.IsReal(folder));
        var ready = new TaskCompletionSource<Dispatcher>();
        HiddenDesktop.Start(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/FrameGrabber;component/Styles.xaml") });
                Theme.Apply("Dark", "Butter");
                ready.SetResult(Dispatcher.CurrentDispatcher);
            }
            catch (Exception ex) { ready.SetException(ex); return; }
            Dispatcher.Run();
        }).ContinueWith(ended => ready.TrySetException(ended.Exception!.InnerExceptions), TaskContinuationOptions.OnlyOnFaulted);
        dispatcher = ready.Task.GetAwaiter().GetResult();
    }

    public void Run(Action test)
    {
        ExceptionDispatchInfo? failure = null;
        dispatcher.Invoke(() =>
        {
            App.Settings.Theme = "Dark";
            App.Settings.Accent = "Butter";
            App.Settings.ExportFolder = null;
            Theme.Apply("Dark", "Butter");
            try { test(); }
            catch (Exception ex) { failure = ExceptionDispatchInfo.Capture(ex); }
            foreach (Window window in Application.Current.Windows.OfType<Window>().ToList()) window.Close();
        });
        failure?.Throw();
    }

    /// <summary>Shows a dialog and runs <paramref name="act"/> once it is up; the dialog is closed if that leaves it open.</summary>
    public static void During(Action showDialog, Action<Window> act)
    {
        Exception? failure = null;
        var before = Application.Current.Windows.OfType<Window>().Where(w => w.IsVisible).ToList();
        var waits = 0;
        void Act()
        {
            var window = Application.Current.Windows.OfType<Window>().LastOrDefault(w => w.IsVisible && !before.Contains(w));
            if (window is null)
            {
                if (++waits < 1000) Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, Act);
                else failure = new InvalidOperationException("No dialog opened.");
                return;
            }
            try { act(window); }
            catch (Exception ex) { failure = ex; }
            if (window.IsVisible) window.Close();
        }
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, Act);
        showDialog();
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    public static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    public static void Press(Window window, Key key)
    {
        var target = Keyboard.FocusedElement as UIElement ?? window;
        var source = PresentationSource.FromVisual(window)!;
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
        Settle();
    }

    public static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    public static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var deeper in All<T>(child)) yield return deeper;
        }
    }

    public static T Named<T>(FrameworkElement root, string name) where T : class => (T)root.FindName(name)!;

    public void Dispose() => dispatcher.InvokeShutdown();
}

[CollectionDefinition("ui")]
public sealed class UiCollection : ICollectionFixture<Ui>;
