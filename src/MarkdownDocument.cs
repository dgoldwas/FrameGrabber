using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

namespace FrameGrabber;

/// <summary>
/// Draws the Markdown docs/HELP.md is written in, in the app's colors: headings, one-line paragraphs, lists of one level,
/// tables, bold, `code` and links. After WB Tunes' help; it knows nothing else, so the help can't use anything else.
/// </summary>
public static partial class MarkdownDocument
{
    [GeneratedRegex(@"^(?:-|(?<number>\d+)\.)\s+(?<text>.*)$")]
    private static partial Regex ListItemPattern();
    [GeneratedRegex(@"^(#{1,6})\s+(.*)$")]
    private static partial Regex HeadingPattern();
    [GeneratedRegex(@"`(?<code>[^`]+)`|\*\*(?<bold>.+?)\*\*|\[(?<text>[^\]]+)\]\((?<url>[^)\s]+)\)")]
    private static partial Regex InlinePattern();
    [GeneratedRegex(@"^[\s|:-]+$", RegexOptions.Multiline)]
    private static partial Regex TableRulePattern();
    [GeneratedRegex(@"^#{1,6}\s+", RegexOptions.Multiline)]
    private static partial Regex HeadingMarkPattern();

    /// <summary>The words as they read on the page, for searching.</summary>
    public static string PlainText(string markdown)
    {
        var text = HeadingMarkPattern().Replace(TableRulePattern().Replace(markdown, ""), "");
        return InlinePattern().Replace(text, m => m.Groups["code"].Value + m.Groups["bold"].Value + m.Groups["text"].Value);
    }

    /// <param name="marks">Words to mark, such as what was typed in the search box.</param>
    /// <param name="follow">Called with a link's target when it is chosen.</param>
    public static FlowDocument Render(string title, string markdown, IReadOnlyList<string> marks, Action<string> follow)
    {
        var page = new FlowDocument { PagePadding = new Thickness(28, 22, 28, 28), FontSize = 14, LineHeight = 21, TextAlignment = TextAlignment.Left };
        page.SetResourceReference(FlowDocument.FontFamilyProperty, "UiFont");
        page.SetResourceReference(FlowDocument.ForegroundProperty, "TextBrush");
        var writer = new Writer(marks, follow);
        page.Blocks.Add(writer.Heading(title, 1));

        var lines = markdown.Split('\n');
        List? list = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (ListItemPattern().Match(line) is { Success: true } item)
            {
                if (list is null)
                {
                    list = new List { MarkerStyle = item.Groups["number"].Success ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc, Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(22, 0, 0, 0) };
                    page.Blocks.Add(list);
                }
                list.ListItems.Add(new ListItem(writer.Paragraph(item.Groups["text"].Value, 4)));
                continue;
            }
            list = null;
            if (line.Length == 0) continue;
            if (HeadingPattern().Match(line) is { Success: true } heading) page.Blocks.Add(writer.Heading(heading.Groups[2].Value, heading.Groups[1].Length));
            else if (line.StartsWith('|'))
            {
                var rows = lines.Skip(i).TakeWhile(l => l.StartsWith('|')).ToArray();
                i += rows.Length - 1;
                page.Blocks.Add(writer.Table(rows));
            }
            else page.Blocks.Add(writer.Paragraph(line, 10));
        }
        return page;
    }

    private sealed class Writer(IReadOnlyList<string> marks, Action<string> follow)
    {
        public Paragraph Paragraph(string text, double below)
        {
            var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, below) };
            Write(paragraph.Inlines, text);
            return paragraph;
        }

        public Paragraph Heading(string text, int level)
        {
            var heading = Paragraph(text, level == 1 ? 14 : 6);
            heading.FontSize = level == 1 ? 24 : 16.5;
            heading.FontWeight = FontWeights.SemiBold;
            heading.LineHeight = double.NaN;
            if (level > 1) heading.Margin = new Thickness(0, 20, 0, 6);
            return heading;
        }

        /// <summary>The first row is the header; the second is the line of hyphens under it.</summary>
        public Table Table(string[] rows)
        {
            var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 2, 0, 14) };
            var group = new TableRowGroup();
            table.RowGroups.Add(group);
            foreach (var line in rows.Where((_, n) => n != 1))
            {
                var row = new TableRow();
                foreach (var text in line.Trim().Trim('|').Split('|'))
                {
                    var words = Paragraph(text.Trim(), 0);
                    if (group.Rows.Count == 0)
                    {
                        words.FontWeight = FontWeights.SemiBold;
                        words.FontSize = 12.5;
                        words.SetResourceReference(TextElement.ForegroundProperty, "MutedBrush");
                    }
                    var cell = new TableCell(words) { Padding = new Thickness(0, 5, 14, 5), BorderThickness = new Thickness(0, 0, 0, 1) };
                    cell.SetResourceReference(TableCell.BorderBrushProperty, "HairlineBrush");
                    row.Cells.Add(cell);
                }
                group.Rows.Add(row);
            }
            return table;
        }

        private void Write(InlineCollection into, string text)
        {
            var at = 0;
            foreach (Match m in InlinePattern().Matches(text))
            {
                Plain(into, text[at..m.Index]);
                at = m.Index + m.Length;
                if (m.Groups["url"].Success)
                {
                    var target = m.Groups["url"].Value;
                    var link = new Hyperlink { ToolTip = target.StartsWith('#') ? null : target };
                    link.SetResourceReference(TextElement.ForegroundProperty, "AccentInkBrush");
                    link.Click += (_, _) => follow(target);
                    Plain(link.Inlines, m.Groups["text"].Value);
                    into.Add(link);
                }
                else if (m.Groups["bold"].Success)
                {
                    var bold = new Span { FontWeight = FontWeights.SemiBold };
                    Plain(bold.Inlines, m.Groups["bold"].Value);
                    into.Add(bold);
                }
                else
                {
                    var code = new Span { FontSize = 13 };
                    code.SetResourceReference(TextElement.FontFamilyProperty, "MonoFont");
                    code.SetResourceReference(TextElement.BackgroundProperty, "ControlBrush");
                    Plain(code.Inlines, m.Groups["code"].Value);
                    into.Add(code);
                }
            }
            Plain(into, text[at..]);
        }

        /// <summary>Plain text, with the words searched for marked.</summary>
        private void Plain(InlineCollection into, string text)
        {
            var at = 0;
            while (at < text.Length)
            {
                var (start, length) = marks.Select(w => (Start: text.IndexOf(w, at, StringComparison.CurrentCultureIgnoreCase), w.Length))
                    .Where(f => f.Start >= 0).OrderBy(f => f.Start).ThenByDescending(f => f.Length).FirstOrDefault((text.Length, 0));
                if (start > at) into.Add(new Run(text[at..start]));
                if (length > 0)
                {
                    var found = new Run(text.Substring(start, length));
                    found.SetResourceReference(TextElement.BackgroundProperty, "FoundBrush");
                    into.Add(found);
                }
                at = start + length;
            }
        }
    }
}
