using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace FrameGrabber;

/// <summary>One page of the Help window.</summary>
/// <param name="Anchors">The GitHub anchors of the topic's heading and of those inside it, so links can find it.</param>
public sealed record HelpTopic(string Group, string Title, string Body, IReadOnlyList<string> Anchors)
{
    /// <summary>What a search looks through: the text as it reads, without the Markdown.</summary>
    public string SearchText { get; } = Title + "\n" + MarkdownDocument.PlainText(Body);
}

/// <summary>
/// The Help window's topics, read from the copy of docs/HELP.md built into the program: each "#" heading is a group and each
/// "##" heading below one is a topic.
/// </summary>
public static partial class HelpContent
{
    /// <summary>Stands for the first topic of the Questions group.</summary>
    public const string FaqAnchor = "faq";
    private const string Questions = "Questions";

    public static IReadOnlyList<HelpTopic> Topics { get; } = Load();

    private static List<HelpTopic> Load()
    {
        using var stream = typeof(HelpContent).Assembly.GetManifestResourceStream("FrameGrabber.Help.md")
            ?? throw new InvalidOperationException("This copy of FrameGrabber was built without its help.");
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var topics = new List<HelpTopic>();
        string group = "", title = "";
        var body = new StringBuilder();
        void Finish()
        {
            if (title.Length > 0)
            {
                var text = body.ToString().Trim('\n');
                var anchors = Headings().Matches(text).Select(m => Slug(m.Groups[2].Value)).Prepend(Slug(title));
                if (group == Questions && topics.All(t => t.Group != Questions)) anchors = anchors.Append(FaqAnchor);
                topics.Add(new(group, title, text, anchors.ToArray()));
            }
            title = "";
            body.Clear();
        }
        while (reader.ReadLine() is { } line)
        {
            if (Headings().Match(line) is { Success: true } heading && heading.Groups[1].Length <= 2)
            {
                Finish();
                if (heading.Groups[1].Length == 1) group = heading.Groups[2].Value;
                else title = heading.Groups[2].Value;
            }
            else body.Append(line).Append('\n');
        }
        Finish();
        return topics;
    }

    /// <summary>The anchor GitHub gives a heading: lower case, punctuation dropped, spaces as hyphens.</summary>
    private static string Slug(string heading) =>
        string.Concat(heading.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ' ')).Replace(' ', '-');

    [GeneratedRegex(@"^(#{1,6})\s+(.*?)\s*$", RegexOptions.Multiline)]
    private static partial Regex Headings();
}

/// <summary>Where Help sends people on the web.</summary>
public static class HelpLinks
{
    public const string Repository = $"https://github.com/{UpdateService.Repository}";
    public const string WarmButter = "https://warmbutter.com";

    /// <summary>Opens an address in the browser. The tests put their own here; a test never opens a real one.</summary>
    public static Action<string> Launch { get; set; } = address =>
    {
        if (App.Hosted) throw new InvalidOperationException("Only FrameGrabber.exe opens the browser.");
        Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
    };

    /// <summary>A new GitHub issue with the versions a report needs filled in. Nothing is sent until the user submits it there.</summary>
    public static string NewIssue
    {
        get
        {
            var body = "**What happened**\n\n\n**What you expected to happen**\n\n\n**How to make it happen**\n\n1. \n\n" +
                $"---\nFrameGrabber {UpdateService.CurrentVersion} · {RuntimeInformation.OSDescription.Trim()} · {RuntimeInformation.OSArchitecture}";
            return $"{Repository}/issues/new?body={Uri.EscapeDataString(body)}";
        }
    }

    public static void Open(Window owner, string address)
    {
        try { Launch(address); }
        catch (Exception)
        {
            // The filled-in text makes the issue's address far too long to read or type.
            var shown = address.Split('?')[0];
            Dialogs.Tell(owner, "Couldn't open your web browser", $"The address is:\n\n{shown}");
        }
    }
}
