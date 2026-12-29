using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace FrameGrabber;

/// <summary>
/// Questions and messages in the app's own glass style, as in WB Tunes, in place of the plain Windows message box. News that
/// needs no answer goes in a toast instead (see <see cref="ToastHost"/>).
/// </summary>
public static class Dialogs
{
    /// <summary>Tells the user something they asked for, with just a Close button. Web addresses in <paramref name="links"/> stand under it.</summary>
    public static void Tell(Window owner, string title, string message, params string[] links)
    {
        var close = MakeButton("Close", primary: true);
        close.IsDefault = close.IsCancel = true;
        var dialog = Card(owner, title, message, close);
        var text = ((StackPanel)((Grid)dialog.Content).Children[0]).Children.OfType<TextBlock>().Last();
        foreach (var address in links)
        {
            var link = new Hyperlink(new Run(address));
            link.SetResourceReference(TextElement.ForegroundProperty, "AccentInkBrush");
            link.Click += (_, _) => HelpLinks.Open(dialog, address);
            text.Inlines.Add(new LineBreak());
            text.Inlines.Add(link);
        }
        dialog.Loaded += (_, _) => close.Focus();
        dialog.ShowDialog();
    }

    /// <summary>
    /// Offers <paramref name="choices"/> as buttons, with Cancel before them. The first is the main one: it stands at the
    /// right-hand end and answers Enter. Returns the index chosen, or -1 for Cancel and Esc.
    /// </summary>
    public static int Choose(Window owner, string title, string message, params string[] choices)
    {
        var result = -1;
        var cancel = MakeButton("Cancel", primary: false);
        cancel.IsCancel = true;
        var buttons = new List<Button> { cancel };
        for (var i = choices.Length - 1; i >= 0; i--)
        {
            var index = i;
            var button = MakeButton(choices[i], primary: i == 0);
            button.IsDefault = i == 0;
            button.Click += (_, _) =>
            {
                result = index;
                Window.GetWindow(button)!.DialogResult = true;
            };
            buttons.Add(button);
        }
        var dialog = Card(owner, title, message, [.. buttons]);
        dialog.Loaded += (_, _) => buttons[^1].Focus();
        dialog.ShowDialog();
        return result;
    }

    /// <summary>The title, the message and the buttons along the bottom right. It has no title bar, and is moved by dragging anywhere on it.</summary>
    private static Window Card(Window owner, string title, string message, params Button[] buttons)
    {
        var text = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
        text.SetResourceReference(TextBlock.ForegroundProperty, "BodyTextBrush");
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
        foreach (var button in buttons)
        {
            if (row.Children.Count > 0) button.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(button);
        }

        var root = new Grid
        {
            Width = 460,
            Children =
            {
                new StackPanel
                {
                    Margin = new Thickness(24, 22, 24, 22),
                    Children =
                    {
                        new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) },
                        text,
                        row,
                    },
                },
            },
        };
        root.SetResourceReference(Panel.BackgroundProperty, "DialogBrush");

        var dialog = new Window
        {
            Title = title,
            Content = root,
            Owner = owner,
            Style = (Style)Application.Current.FindResource("ThemedWindow"),
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        root.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) dialog.DragMove(); };
        WindowFrame.Attach(dialog, root, null, null, null, 0);
        return dialog;
    }

    private static Button MakeButton(string text, bool primary) => new()
    {
        Content = text,
        MinWidth = 84,
        Style = (Style)Application.Current.FindResource(primary ? "PrimaryButton" : typeof(Button)),
    };
}
