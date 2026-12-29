using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;

namespace FrameGrabber;

/// <summary>
/// Help › FrameGrabber Help (F1): the guide and the questions, searchable, as in WB Tunes. Links between topics stay in the
/// window; other links open in the browser.
/// </summary>
public partial class HelpWindow : Window
{
    private readonly ICollectionView view = new ListCollectionView(HelpContent.Topics.ToList());
    private string[] words = [], marks = [];

    public HelpWindow()
    {
        InitializeComponent();
        WindowFrame.Attach(this, Root, null, MaximizeButton, CloseButton, 48);
        WindowPlacement.Track(this, "Help");
        VersionText.Text = $"   Version {UpdateService.CurrentVersion}";
        AddLink("Report a problem…", HelpLinks.NewIssue, "Open a new issue on GitHub, with your FrameGrabber and Windows versions filled in");
        AddLink("What's new", UpdateService.ReleasesPage, "The changes in each version, on GitHub");
        AddLink("FrameGrabber on GitHub", HelpLinks.Repository, HelpLinks.Repository);
        AddLink("Warm Butter Design", HelpLinks.WarmButter, HelpLinks.WarmButter);

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(HelpTopic.Group)));
        view.Filter = o => words.All(w => ((HelpTopic)o).SearchText.Contains(w, StringComparison.CurrentCultureIgnoreCase));
        TopicList.ItemsSource = view;
        TopicList.SelectedIndex = 0;
        Loaded += (_, _) => SearchBox.Focus();
    }

    private void AddLink(string text, string address, string tip)
    {
        var link = new Hyperlink(new Run(text)) { ToolTip = tip };
        link.SetResourceReference(TextElement.ForegroundProperty, "AccentInkBrush");
        link.Click += (_, _) => HelpLinks.Open(this, address);
        Links.Children.Add(new TextBlock(link) { Margin = new Thickness(0, 0, 0, 6), HorizontalAlignment = HorizontalAlignment.Left });
    }

    /// <summary>Shows the topic that holds <paramref name="anchor"/>: a heading's GitHub anchor, or <see cref="HelpContent.FaqAnchor"/>.</summary>
    public bool ShowTopic(string anchor)
    {
        if (HelpContent.Topics.FirstOrDefault(t => t.Anchors.Contains(anchor)) is not { } topic) return false;
        if (!view.Contains(topic)) SearchBox.Clear();
        TopicList.SelectedItem = topic;
        TopicList.ScrollIntoView(topic);
        return true;
    }

    private void Topic_SelectionChanged(object s, SelectionChangedEventArgs e) => ShowSelected();

    private void ShowSelected()
    {
        if (TopicList.SelectedItem is not HelpTopic topic) return;
        Viewer.Document = MarkdownDocument.Render(topic.Title, topic.Body, marks, Follow);
        (Viewer.Template?.FindName("PART_ContentHost", Viewer) as ScrollViewer)?.ScrollToHome();
    }

    private void Follow(string target)
    {
        if (target.StartsWith('#')) ShowTopic(target[1..]);
        else HelpLinks.Open(this, target);
    }

    private void Search_TextChanged(object s, TextChangedEventArgs e)
    {
        words = SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1).ToArray();
        // What was typed is marked as a whole, and the longer words on their own; "in" would light up half the page.
        marks = words.Append(string.Join(' ', words)).Where(w => w.Length > 2).Distinct().ToArray();
        var before = TopicList.SelectedItem;
        view.Refresh();
        NoMatch.Visibility = view.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        // With no match the last page stays, but without marks that no longer say anything.
        if (view.IsEmpty) return;
        TopicList.SelectedItem = before is not null && view.Contains(before) ? before : TopicList.Items[0];
        ShowSelected(); // again, with the new words marked
    }

    private void Window_PreviewKeyDown(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (SearchBox.Text.Length == 0) Close();
            else { SearchBox.Clear(); SearchBox.Focus(); }
        }
        else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            // The page has a search bar of its own for this, which only looks through the open topic.
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
        else if (e.Key is Key.Down or Key.Up && SearchBox.IsKeyboardFocused && !view.IsEmpty)
        {
            TopicList.SelectedIndex = Math.Clamp(TopicList.SelectedIndex + (e.Key == Key.Down ? 1 : -1), 0, TopicList.Items.Count - 1);
            TopicList.ScrollIntoView(TopicList.SelectedItem);
        }
        else return;
        e.Handled = true;
    }
}
