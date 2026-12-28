using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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

    public static TheoryData<double, double> Sizes => new() { { 760, 560 }, { 860, 700 }, { 979, 600 }, { 980, 560 }, { 1000, 700 }, { 1100, 640 }, { 1160, 700 }, { 1240, 840 }, { 1600, 900 } };

    private static MainWindow Sized(double width, double height)
    {
        var window = new MainWindow();
        window.Show();
        (window.Width, window.Height) = (width, height); // after it opened where the last test left it
        Ui.Named<StackPanel>(window, "TransportPanel").IsEnabled = true;
        Ui.Named<ComboBox>(window, "ChapterPicker").ItemsSource = new[] { new { Title = "A chapter with quite a long name, to make its picker as wide as it gets" } };
        Ui.Named<ComboBox>(window, "ChapterPicker").SelectedIndex = 0;
        Ui.Named<Border>(window, "ChapterBar").Visibility = Visibility.Visible;
        Ui.Settle();
        Assert.Equal(width, window.ActualWidth, 1.0);
        Assert.Equal(height, window.ActualHeight, 1.0);
        return window;
    }

    private static Rect Bounds(FrameworkElement element, Visual root) => element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Every_transport_button_is_whole_at_every_size(double width, double height) => ui.Run(() =>
    {
        var window = Sized(width, height);
        var row = Ui.Named<TransportRow>(window, "TransportControls");
        var controls = Ui.All<Control>(row).Where(c => c is Button or ComboBox or TextBox && c.TemplatedParent is null).ToList();
        Assert.Equal(13, controls.Count);
        foreach (var control in controls)
        {
            // Whole in every panel around it, since any of them may clip.
            for (var parent = VisualTreeHelper.GetParent(control); parent != VisualTreeHelper.GetParent(row); parent = VisualTreeHelper.GetParent(parent))
            {
                var around = (FrameworkElement)parent;
                var whole = new Rect(-0.5, -0.5, around.ActualWidth + 1, around.ActualHeight + 1);
                Assert.True(whole.Contains(Bounds(control, around)), $"{control} {control.ToolTip}: {Bounds(control, around)} in {around} {whole}");
            }
            foreach (var other in controls.Where(c => c != control))
            {
                var shared = Rect.Intersect(Bounds(control, row), Bounds(other, row));
                Assert.True(shared.IsEmpty || shared.Width < 0.5 || shared.Height < 0.5, $"{control} overlaps {other}");
            }
        }
    });

    [Theory]
    [InlineData(1240, true)]
    [InlineData(1000, false)]
    public void The_export_buttons_stay_beside_the_steps_while_there_is_room(double width, bool beside) => ui.Run(() =>
    {
        var window = Sized(width, 840);
        var row = Ui.Named<TransportRow>(window, "TransportControls");
        var export = Bounds(Ui.Named<Button>(window, "ExportButton"), row);
        Assert.Equal(row.ActualWidth, export.Right, 1.0);
        Assert.Equal(beside, export.Top < 1);
    });

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Toasts_never_cover_the_export_buttons(double width, double height) => ui.Run(() =>
    {
        var window = Sized(width, height);
        var root = (FrameworkElement)window.Content;
        var toasts = Ui.Named<ToastHost>(window, "Toasts");
        var scroller = Ui.Named<ScrollViewer>(window, "BodyScroller");
        void Check()
        {
            for (var at = 0.0; ; at += 20)
            {
                scroller.ScrollToVerticalOffset(at);
                Ui.Settle();
                var cards = toasts.Children.OfType<Border>().Where(c => c.IsVisible).Select(c => Bounds(c, root)).ToList();
                Assert.NotEmpty(cards);
                foreach (var card in cards)
                {
                    foreach (var name in new[] { "ExportButton", "ExportAllButton", "AddQueueButton" })
                        Assert.False(card.IntersectsWith(Bounds(Ui.Named<Button>(window, name), root)), $"{name} is covered at scroll {at}");
                    Assert.True(card.Top >= 40 && card.Bottom <= root.ActualHeight - 43.5, $"{card} at scroll {at}");
                }
                if (at >= scroller.ScrollableHeight) return;
            }
        }
        Call(window, "ShowNews", "Exported Sample.png", null!, false);
        Check();
        var words = string.Concat(Enumerable.Repeat("Something went wrong while saving this frame. ", 12));
        foreach (var n in new[] { "1", "2", "3" }) Call(window, "ShowNews", words + n, "Export failed", true);
        Check();
        // Older warnings that had no room come back once the newer ones are closed.
        while (toasts.Texts.Count > 1)
        {
            var newest = toasts.Children.OfType<Border>().Last();
            Ui.Click(Ui.All<Button>(newest).Single(b => AutomationProperties.GetName(b) == "Dismiss"));
            Ui.Settle();
            Assert.True(toasts.Children.OfType<Border>().Last().IsVisible);
        }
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
