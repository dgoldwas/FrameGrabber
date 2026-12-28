using System.Windows;
using System.Windows.Controls;

namespace FrameGrabber;

/// <summary>
/// Lays out the row under the timeline: the step and chapter groups on the left (a WrapPanel) and the jump, queue and export
/// buttons on the right. When a group would be cut off beside the buttons, the buttons take a line of their own below.
/// </summary>
public sealed class TransportRow : Panel
{
    private bool beside;

    protected override Size MeasureOverride(Size available)
    {
        var groups = (Panel)InternalChildren[0];
        var actions = InternalChildren[1];
        var all = new Size(double.PositiveInfinity, double.PositiveInfinity);
        actions.Measure(all);
        groups.Measure(all); // each group's full width, before any squeezing
        var widest = groups.Children.Cast<UIElement>().Max(g => g.DesiredSize.Width);

        beside = available.Width >= widest + actions.DesiredSize.Width;
        groups.Measure(new Size(beside ? available.Width - actions.DesiredSize.Width : available.Width, double.PositiveInfinity));
        Size left = groups.DesiredSize, right = actions.DesiredSize;
        return beside
            ? new Size(left.Width + right.Width, Math.Max(left.Height, right.Height))
            : new Size(Math.Min(Math.Max(left.Width, right.Width), available.Width), left.Height + right.Height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var groups = InternalChildren[0];
        var actions = InternalChildren[1];
        var width = Math.Min(actions.DesiredSize.Width, size.Width);
        var top = beside ? 0 : groups.DesiredSize.Height;
        groups.Arrange(new Rect(0, 0, beside ? Math.Max(size.Width - width, 0) : size.Width, beside ? size.Height : top));
        actions.Arrange(new Rect(size.Width - width, top, width, Math.Max(size.Height - top, 0)));
        return size;
    }
}
