using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace FrameGrabber.Tests;

[Collection("ui")]
public sealed class MainWindowTests(Ui ui)
{
    private static void Call(MainWindow window, string method, params object[] args) =>
        typeof(MainWindow).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, args);

    private static System.Collections.ObjectModel.ObservableCollection<QueueItem> Queue(MainWindow window) =>
        (System.Collections.ObjectModel.ObservableCollection<QueueItem>)Ui.Named<ListBox>(window, "QueueList").ItemsSource;

    [Fact]
    public void Preferences_opens_from_the_Edit_menu_and_with_Ctrl_comma() => ui.Run(() =>
    {
        var window = new MainWindow();
        window.Show();
        var item = Ui.Named<MenuItem>(window, "EditMenu").Items.OfType<MenuItem>().Last();
        Assert.Equal("_Preferences…", item.Header);
        Assert.Same(FrameCommands.Preferences, item.Command);
        var gesture = FrameCommands.Preferences.InputGestures.OfType<KeyGesture>().Single();
        Assert.Equal((Key.OemComma, ModifierKeys.Control), (gesture.Key, gesture.Modifiers));
        Ui.During(() => FrameCommands.Preferences.Execute(null, window), w => Assert.IsType<PreferencesWindow>(w));
    });

    [Fact]
    public void The_selected_queue_row_has_the_selection_bar() => ui.Run(() =>
    {
        var window = new MainWindow();
        window.Show();
        Queue(window).Add(new QueueItem("00:00:01.00"));
        Queue(window).Add(new QueueItem("00:00:02.00"));
        var list = Ui.Named<ListBox>(window, "QueueList");
        list.SelectedIndex = 1;
        Ui.Settle();
        var marked = Ui.All<ListBoxItem>(list).Where(r => ((Border)r.Template.FindName("ActiveMarker", r)).IsVisible);
        Assert.True(Assert.Single(marked).IsSelected);
        Queue(window).Clear();
    });

    [Theory]
    [InlineData("Cancel", true)]
    [InlineData("Don't save", false)]
    public void Closing_with_an_unsaved_queue_asks(string answer, bool stays) => ui.Run(() =>
    {
        var window = new MainWindow();
        window.Show();
        Queue(window).Add(new QueueItem("00:00:01.00"));
        Ui.During(window.Close, ask =>
        {
            Assert.Equal(["Cancel", "Don't save", "Save"], Ui.All<Button>(ask).Select(b => (string)b.Content));
            Ui.Click(Ui.All<Button>(ask).Single(b => (string)b.Content == answer));
        });
        Assert.Equal(stays, window.IsVisible);
        Queue(window).Clear();
    });

    [Fact]
    public void News_is_a_toast_and_leaves_the_status_bar_alone() => ui.Run(() =>
    {
        var window = new MainWindow();
        window.Show();
        var status = Ui.Named<TextBlock>(window, "StatusText");
        var toasts = Ui.Named<ToastHost>(window, "Toasts");
        var standing = status.Text;
        Call(window, "ShowProgress", "Exporting 1 of 2…");
        Assert.Equal("Exporting 1 of 2…", status.Text);
        Call(window, "EndProgress");
        Call(window, "ShowNews", "Exported 2 queued frames", null!, false);
        Assert.Equal((standing, "Exported 2 queued frames"), (status.Text, Assert.Single(toasts.Texts)));
    });

    [Fact]
    public void A_bad_timecode_is_explained_under_its_field() => ui.Run(() =>
    {
        var window = new MainWindow();
        window.Show();
        Call(window, "ShowJumpProblem", true);
        Assert.True(Ui.Named<TextBlock>(window, "JumpProblem").IsVisible);
        Ui.Named<TextBox>(window, "TimeInput").Text = "2";
        Assert.False(Ui.Named<TextBlock>(window, "JumpProblem").IsVisible);

        var item = new QueueItem("soon") { Problem = "No" };
        item.Timecode = "2";
        Assert.Equal("", item.Problem);
    });
}

[Collection("ui")]
public sealed class ToastAndDialogTests(Ui ui)
{
    [Fact]
    public void News_replaces_news_and_warnings_stay() => ui.Run(() =>
    {
        var toasts = new ToastHost();
        var window = new Window { Content = new Grid { Children = { toasts } }, Width = 900, Height = 600 };
        window.Show();
        toasts.Show("One");
        toasts.Show("It failed", "Problem", warning: true);
        toasts.Show("It failed", "Problem", warning: true);
        toasts.Show("Two");
        Assert.Equal(["Problem\nIt failed", "Two"], toasts.Texts);
        Ui.Settle();

        var card = (Border)toasts.Children[1];
        var root = (FrameworkElement)window.Content;
        var corner = card.TranslatePoint(new Point(card.ActualWidth, card.ActualHeight), root);
        Assert.Equal((380.0, 16.0, 44.0), (Math.Round(card.ActualWidth), Math.Round(root.ActualWidth - corner.X), Math.Round(root.ActualHeight - corner.Y)));
        Ui.Click(Ui.All<Button>(card).Single(b => AutomationProperties.GetName(b) == "Dismiss"));
        Assert.Equal(["Problem\nIt failed"], toasts.Texts);
    });

    [Theory]
    [InlineData(5, 8)]
    [InlineData(150, 16)]
    [InlineData(2000, 30)]
    public void Longer_news_stays_longer(int length, double seconds) =>
        Assert.Equal(seconds, ToastHost.Duration(new string('x', length)).TotalSeconds, 3);

    [Theory]
    [InlineData(Key.Enter, 0)]
    [InlineData(Key.Escape, -1)]
    public void A_question_answers_Enter_with_its_main_button_and_Esc_with_Cancel(Key key, int expected) => ui.Run(() =>
    {
        var owner = new Window();
        owner.Show();
        var choice = -2;
        Ui.During(() => choice = Dialogs.Choose(owner, "Title", "Message", "Install"), w =>
        {
            var buttons = Ui.All<Button>(w).ToList();
            Assert.Equal(["Cancel", "Install"], buttons.Select(b => (string)b.Content));
            Assert.True(buttons[1].IsKeyboardFocused);
            Assert.All(buttons, b => Assert.Equal(32, b.ActualHeight, 1.0));
            Ui.Press(w, key);
        });
        Assert.Equal(expected, choice);
    });
}
