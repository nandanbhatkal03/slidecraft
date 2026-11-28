using System.Windows;
using System.Windows.Media;

namespace slidecraft.Controls;

/// <summary>
/// Draws View &gt; Gridlines over the slide while editing: thin lines every
/// <see cref="Spacing"/> points, with stronger centre lines. Not hit-testable,
/// never exported and never shown in the slideshow.
/// </summary>
public sealed class GridOverlay : FrameworkElement
{
    /// <summary>Distance between gridlines in points (one twelfth of the slide height).</summary>
    public const double Spacing = 45;

    /// <summary>Creates the overlay.</summary>
    public GridOverlay() => IsHitTestVisible = false;

    /// <inheritdoc />
    protected override void OnRender(DrawingContext dc)
    {
        var brush = TryFindResource("App.Brush.Grid") as Brush ?? new SolidColorBrush(Color.FromArgb(0x40, 0x80, 0x80, 0x80));
        var thin = new Pen(brush, 0.75);
        var centre = new Pen(brush, 1.5);
        double w = ActualWidth, h = ActualHeight;

        for (double x = Spacing; x < w; x += Spacing) dc.DrawLine(thin, new Point(x, 0), new Point(x, h));
        for (double y = Spacing; y < h; y += Spacing) dc.DrawLine(thin, new Point(0, y), new Point(w, y));
        dc.DrawLine(centre, new Point(w / 2, 0), new Point(w / 2, h));
        dc.DrawLine(centre, new Point(0, h / 2), new Point(w, h / 2));
    }
}
