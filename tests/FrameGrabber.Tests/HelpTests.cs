using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace FrameGrabber.Tests;

/// <summary>The Help menu, the Help window with its guide, and About. No browser is opened: the addresses are only noted.</summary>
[Collection("ui")]
public sealed class HelpTests(Ui ui)
{
    private const string Repository = "https://github.com/dgoldwas/FrameGrabber";

    private void Run(Action<List<string>> test) => ui.Run(() =>
    {
        var before = HelpLinks.Launch;
        var opened = new List<string>();
        HelpLinks.Launch = opened.Add;
        try { test(opened); }
        finally { HelpLinks.Launch = before; }
    });

    private static MainWindow Open()
    {
        var window = new MainWindow();
        window.Show();
        Ui.Settle();
        return window;
    }

    private static HelpWindow OpenHelp()
    {
        var window = new HelpWindow();
        window.Show();
        Ui.Settle();
        return window;
    }

    private static HelpWindow[] HelpWindows => Application.Current.Windows.OfType<HelpWindow>().Where(w => w.IsVisible).ToArray();
    private static MenuItem Item(MainWindow window, string header) => Ui.Named<MenuItem>(window, "HelpMenu").Items.OfType<MenuItem>().Single(i => ((string)i.Header).Replace("_", "") == header);

    private static void Choose(MainWindow window, string header)
    {
        var item = Item(window, header);
        if (item.Command is RoutedCommand command) command.Execute(null, window);
        else item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Ui.Settle();
    }

    private static string Title(HelpWindow window) => ((HelpTopic)Ui.Named<ListBox>(window, "TopicList").SelectedItem).Title;
    private static string PageText(HelpWindow window) { var page = Ui.Named<FlowDocumentScrollViewer>(window, "Viewer").Document; return new TextRange(page.ContentStart, page.ContentEnd).Text; }

    [Fact]
    public void The_menu_has_the_items_of_every_Warm_Butter_app() => Run(_ =>
    {
        var window = Open();
        var bar = Ui.Named<Menu>(window, "MenuBar").Items.OfType<MenuItem>().ToArray();
        Assert.Equal("HelpMenu", bar[^1].Name);
        Assert.Equal(
            ["FrameGrabber Help", "Frequently asked questions", "Keyboard shortcuts", "-", "Report a problem…", "What's new", "FrameGrabber on GitHub", "Warm Butter Design website", "-", "Check for Updates…", "About FrameGrabber"],
            bar[^1].Items.Cast<Control>().Select(i => i is MenuItem m ? ((string)m.Header).Replace("_", "") : "-"));
        // Alt and a letter picks one item, not several.
        var letters = bar[^1].Items.OfType<MenuItem>().Select(m => char.ToUpper(((string)m.Header)[((string)m.Header).IndexOf('_') + 1])).ToArray();
        Assert.Equal(letters.Length, letters.Distinct().Count());
        // The update command is in no other menu.
        Assert.DoesNotContain(bar[..^1].SelectMany(m => m.Items.OfType<MenuItem>()), m => ((string)m.Header).Contains("update", StringComparison.OrdinalIgnoreCase));
    });

    [Fact]
    public void F1_opens_one_Help_window_and_the_shortcuts_have_no_key() => Run(_ =>
    {
        var window = Open();
        window.Activate();
        Assert.Empty(FrameCommands.Shortcuts.InputGestures);
        var key = Assert.IsType<KeyGesture>(Assert.Single(FrameCommands.Help.InputGestures));
        Assert.Equal((Key.F1, ModifierKeys.None), (key.Key, key.Modifiers));
        Ui.Press(window, Key.F1);
        var help = Assert.Single(HelpWindows);
        Assert.Equal("Getting started", Title(help));
        Choose(window, "Frequently asked questions");
        Assert.Same(help, Assert.Single(HelpWindows));
        Assert.Equal("Questions", ((HelpTopic)Ui.Named<ListBox>(help, "TopicList").SelectedItem).Group);
        help.Close();
        Choose(window, "FrameGrabber Help");
        Assert.NotSame(help, Assert.Single(HelpWindows));
        window.Close();
        Assert.Empty(HelpWindows);
    });

    [Fact]
    public void The_links_go_to_the_right_pages() => Run(opened =>
    {
        var window = Open();
        foreach (var item in new[] { "What's new", "FrameGrabber on GitHub", "Warm Butter Design website", "Report a problem…" }) Choose(window, item);
        Assert.Equal([Repository + "/releases", Repository, "https://warmbutter.com"], opened[..3]);
        Assert.StartsWith(Repository + "/issues/new?body=", opened[3]);
        var body = Uri.UnescapeDataString(opened[3].Split("body=")[1]);
        Assert.Contains("What happened", body);
        Assert.EndsWith($"FrameGrabber {UpdateService.CurrentVersion} · {RuntimeInformation.OSDescription.Trim()} · {RuntimeInformation.OSArchitecture}", body);

        var inWindow = OpenHelp();
        var links = Ui.Named<StackPanel>(inWindow, "Links").Children.OfType<TextBlock>().Select(t => (Hyperlink)t.Inlines.FirstInline).ToArray();
        Assert.Equal(["Report a problem…", "What's new", "FrameGrabber on GitHub", "Warm Butter Design"], links.Select(l => ((Run)l.Inlines.FirstInline).Text));
        var fromMenu = opened.ToArray();
        opened.Clear();
        foreach (var link in links) link.DoClick();
        Assert.Equal([fromMenu[3], fromMenu[0], fromMenu[1], fromMenu[2]], opened);
    });

    [Fact]
    public void Without_a_browser_the_address_is_shown() => Run(_ =>
    {
        HelpLinks.Launch = _ => throw new Win32Exception("No application is associated.");
        var window = Open();
        void Shows(string item, string address) =>
            Ui.During(() => Choose(window, item), w => Assert.Contains(Ui.All<TextBlock>(w), t => t.Text.EndsWith("\n" + address)));
        Shows("FrameGrabber on GitHub", Repository);
        Shows("Report a problem…", Repository + "/issues/new");
    });

    [Fact]
    public void About_says_what_the_app_is() => Run(opened =>
    {
        var window = Open();
        Ui.During(() => Choose(window, "About FrameGrabber"), w =>
        {
            var text = Ui.All<TextBlock>(w).Single(t => t.Inlines.OfType<Hyperlink>().Any());
            var words = string.Join("\n", Runs(text).Select(r => r.Text));
            Assert.Contains(Ui.All<TextBlock>(w), t => t.Text == $"FrameGrabber {UpdateService.CurrentVersion}");
            foreach (var part in new[] { "Warm Butter Design", "full-resolution PNG", "Copyright (c) 2026", "MIT License", "https://warmbutter.com", Repository }) Assert.Contains(part, words);
            foreach (var link in text.Inlines.OfType<Hyperlink>()) link.DoClick();
        });
        Assert.Equal(["https://warmbutter.com", Repository], opened);
    });

    [Fact]
    public void The_search_hint_stays_until_something_is_typed() => Run(_ =>
    {
        var window = OpenHelp();
        window.Activate();
        var (box, hint) = (Ui.Named<TextBox>(window, "SearchBox"), Ui.Named<TextBlock>(window, "SearchHint"));
        Assert.True(box.IsFocused);
        Assert.Equal((true, "Search help"), (hint.IsVisible, hint.Text));
        box.Text = "q";
        Ui.Settle();
        Assert.False(hint.IsVisible);
        Ui.Press(window, Key.Escape);
        Assert.Equal(("", true), (box.Text, hint.IsVisible));
        Ui.Press(window, Key.Escape);
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void A_search_finds_topics_with_every_word_and_marks_them() => Run(_ =>
    {
        var window = OpenHelp();
        var (box, list) = (Ui.Named<TextBox>(window, "SearchBox"), Ui.Named<ListBox>(window, "TopicList"));
        box.Text = "washed out";
        Ui.Settle();
        Assert.InRange(list.Items.Count, 1, HelpContent.Topics.Count - 1);
        Assert.All(list.Items.Cast<HelpTopic>(), t => Assert.True(t.SearchText.Contains("washed", StringComparison.CurrentCultureIgnoreCase) && t.SearchText.Contains("out", StringComparison.CurrentCultureIgnoreCase)));
        var found = Application.Current.FindResource("FoundBrush");
        var page = Ui.Named<FlowDocumentScrollViewer>(window, "Viewer").Document;
        Assert.Contains(Runs(page), r => r.Background == found && r.Text == "washed out");

        box.Text = "nothing says this";
        Assert.True(Ui.Named<TextBlock>(window, "NoMatch").Visibility == Visibility.Visible && list.Items.Count == 0);
        // Markdown and addresses behind links are not words on the page.
        foreach (var hidden in new[] { "**", "](", "|--", "releases/latest" })
        {
            box.Text = hidden;
            Assert.Empty(list.Items);
        }
        box.Clear();
        Ui.Settle();
        Assert.Equal(HelpContent.Topics.Count, list.Items.Count);
        Assert.DoesNotContain(Runs(Ui.Named<FlowDocumentScrollViewer>(window, "Viewer").Document), r => r.Background == found);
    });

    private static IEnumerable<Run> Runs(DependencyObject part) =>
        LogicalTreeHelper.GetChildren(part).OfType<DependencyObject>().SelectMany(c => c is Run r ? [r] : Runs(c));

    private static IEnumerable<Hyperlink> LinksIn(DependencyObject part) =>
        LogicalTreeHelper.GetChildren(part).OfType<DependencyObject>().SelectMany(c => c is Hyperlink l ? [l] : LinksIn(c));

    [Fact]
    public void Every_topic_is_drawn_from_its_top_and_its_links_work() => Run(opened =>
    {
        var window = OpenHelp();
        var list = Ui.Named<ListBox>(window, "TopicList");
        var viewer = Ui.Named<FlowDocumentScrollViewer>(window, "Viewer");
        var links = 0;
        Assert.Equal(["Start here", "Questions", "Using FrameGrabber", "Updates and help"], HelpContent.Topics.Select(t => t.Group).Distinct());
        foreach (var mode in new[] { "Dark", "Light" })
        {
            Theme.Apply(mode, "Butter");
            foreach (var topic in HelpContent.Topics)
            {
                list.SelectedItem = topic;
                Ui.Settle();
                var scroller = Ui.All<ScrollViewer>(viewer).First();
                Assert.Equal(0, scroller.VerticalOffset);
                scroller.ScrollToEnd();
                Ui.Settle();
                var text = PageText(window);
                Assert.StartsWith(topic.Title, text);
                foreach (var mark in new[] { "**", "`", "](", "|", "##" }) Assert.DoesNotContain(mark, text);
                foreach (var target in Regex.Matches(topic.Body, @"\]\(#([^)]+)\)").Select(m => m.Groups[1].Value))
                    Assert.Contains(HelpContent.Topics, t => t.Anchors.Contains(target));
                foreach (var link in LinksIn(viewer.Document).ToArray())
                {
                    links++;
                    var before = opened.Count;
                    link.DoClick();
                    Assert.True(opened.Count > before || Title(window) != topic.Title, $"A link in {topic.Title} does nothing.");
                    list.SelectedItem = topic;
                }
            }
        }
        Assert.True(links > 0);
        Assert.All(opened, address => Assert.StartsWith("https://", address));
    });

    /// <summary>The guide names menu items in bold, as Menu › Item; each must be there.</summary>
    [Fact]
    public void The_guide_names_real_menu_items_and_shortcuts() => Run(_ =>
    {
        var window = Open();
        var menus = Ui.Named<Menu>(window, "MenuBar").Items.OfType<MenuItem>().ToDictionary(m => ((string)m.Header).Replace("_", ""),
            m => m.Items.OfType<MenuItem>().Select(i => ((string)i.Header).Replace("_", "")).ToArray());
        var guide = string.Join("\n", HelpContent.Topics.Select(t => t.Body));
        var named = Regex.Matches(guide, @"\*\*(\w+) › ([^*]+)\*\*").Select(m => (Menu: m.Groups[1].Value, Item: m.Groups[2].Value)).ToArray();
        Assert.True(named.Length > 10);
        // "Update to…" is what the update item says once there is a release.
        foreach (var (menu, item) in named.Where(n => n.Item != "Update to…")) Assert.Contains(item, menus[menu]);

        var keys = HelpContent.Topics.Single(t => t.Title == "Keyboard shortcuts").Body;
        var commands = typeof(FrameCommands).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (RoutedUICommand)f.GetValue(null)!);
        foreach (var gesture in commands.SelectMany(c => c.InputGestures.OfType<KeyGesture>()))
            Assert.Matches($@"\| ([^|]* )?{Regex.Escape(gesture.DisplayString)}( [^|]*)? \|", keys);
    });

    [Fact]
    public void The_window_remembers_its_place_and_comes_back_on_screen() => Run(_ =>
    {
        var window = OpenHelp();
        var area = SystemParameters.WorkArea;
        (window.Left, window.Top, window.Width, window.Height) = (area.Left + 30, area.Top + 20, 760, 500);
        Ui.Settle();
        window.WindowState = WindowState.Maximized;
        Ui.Settle();
        window.Close();
        window = OpenHelp();
        Assert.Equal(WindowState.Maximized, window.WindowState);
        window.WindowState = WindowState.Normal;
        Ui.Settle();
        Assert.Equal((area.Left + 30, area.Top + 20, 760, 500), (Math.Round(window.Left), Math.Round(window.Top), Math.Round(window.Width), Math.Round(window.Height)));
        window.Close();

        // Saved on a monitor that is gone, far away.
        var saved = WindowPlacement.Load("Help")!;
        var gone = new PixelRect(90_000, 90_000, 1920, 1080);
        WindowPlacement.Save("Help", saved with { Monitor = "GONE", MonitorBounds = gone, Normal = saved.Normal with { Left = 90_100, Top = 90_100 } });
        window = OpenHelp();
        Assert.True(area.Contains(new Rect(window.Left + 8, window.Top, window.ActualWidth - 16, window.ActualHeight - 8)), $"{window.Left},{window.Top}");
    });
}
