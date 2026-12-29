using System.Windows;

namespace FrameGrabber;

// The Help menu: the Help window (F1), the links to GitHub and warmbutter.com, and About. Its update item is in MainWindow.Updates.cs.
public partial class MainWindow
{
    private HelpWindow? help;

    /// <summary>Opens the Help window, or brings the open one forward, at the topic holding <paramref name="anchor"/> when one is given.</summary>
    private void ShowHelp(string? anchor = null)
    {
        if (help is null)
        {
            help = new HelpWindow { Owner = this };
            help.Closed += (_, _) => help = null;
            help.Show();
        }
        else help.Activate();
        if (anchor is not null) help.ShowTopic(anchor);
    }

    private void Faq_Click(object s, RoutedEventArgs e) => ShowHelp(HelpContent.FaqAnchor);
    private void ReportProblem_Click(object s, RoutedEventArgs e) => HelpLinks.Open(this, HelpLinks.NewIssue);
    private void WhatsNew_Click(object s, RoutedEventArgs e) => HelpLinks.Open(this, UpdateService.ReleasesPage);
    private void GitHub_Click(object s, RoutedEventArgs e) => HelpLinks.Open(this, HelpLinks.Repository);
    private void WarmButter_Click(object s, RoutedEventArgs e) => HelpLinks.Open(this, HelpLinks.WarmButter);

    private void About_Click(object s, RoutedEventArgs e) =>
        Dialogs.Tell(this, $"FrameGrabber {UpdateService.CurrentVersion}",
            "Warm Butter Design\n\nSaves exact frames of a video as full-resolution PNG pictures.\n\n" +
            "Copyright (c) 2026 Warm Butter Design. Free and open source under the MIT License.\n",
            HelpLinks.WarmButter, HelpLinks.Repository);
}
