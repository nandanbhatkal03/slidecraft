using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using slidecraft.ViewModels;

namespace slidecraft.Controls;

/// <summary>
/// Builds read-only visuals for slide elements. Shared by the thumbnails,
/// the slide sorter and the slideshow so they all render slides the same way.
/// </summary>
public static class SlideRenderer
{
    /// <summary>Slide width in points.</summary>
    public const double SlideWidth = 960;

    /// <summary>Slide height in points.</summary>
    public const double SlideHeight = 540;

    /// <summary>Fill <paramref name="canvas"/> with the visuals of <paramref name="slide"/>.</summary>
    public static void Render(Canvas canvas, SlideViewModel slide)
    {
        canvas.Children.Clear();
        foreach (var element in slide.Elements)
        {
            var visual = CreateVisual(element);
            if (visual is null) continue;
            Canvas.SetLeft(visual, element.X);
            Canvas.SetTop(visual, element.Y);
            canvas.Children.Add(visual);
        }
    }

    /// <summary>
    /// Create a static visual for <paramref name="element"/>, or <c>null</c>
    /// when there is nothing to show (e.g. an empty placeholder or an image
    /// that failed to decode).
    /// </summary>
    public static FrameworkElement? CreateVisual(ElementViewModel element)
    {
        if (element.IsText)
        {
            if (element.IsEmptyPlaceholder) return null;
            return new TextBlock
            {
                Text = element.Text,
                FontSize = element.FontSize,
                FontFamily = element.FontFamilyValue,
                FontWeight = element.FontWeightValue,
                FontStyle = element.Italic ? FontStyles.Italic : FontStyles.Normal,
                TextDecorations = element.TextDecorationsValue,
                TextAlignment = element.TextAlignmentValue,
                Foreground = BrushFromHex(element.ColorHex),
                TextWrapping = TextWrapping.Wrap,
                Width = element.Width,
                Height = element.Height,
                Padding = ElementViewModel.TextPadding,
                VerticalAlignment = element.VerticalAlignmentValue
            }.WithTextOptions().WrapForAnchor(element);
        }
        if (element.IsImage && element.ImageSource is not null)
        {
            return new Image
            {
                Source = element.ImageSource,
                Stretch = Stretch.Fill,
                Width = element.Width,
                Height = element.Height
            };
        }
        return null;
    }

    /// <summary>Ideal formatting (exact shaping at any scale, for Kannada conjuncts) and automatic anti-aliasing.</summary>
    private static TextBlock WithTextOptions(this TextBlock text)
    {
        TextOptions.SetTextFormattingMode(text, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(text, TextRenderingMode.Auto);
        return text;
    }

    /// <summary>Put a text block in a fixed-size box so its vertical anchor (top/middle/bottom) applies.</summary>
    private static FrameworkElement WrapForAnchor(this TextBlock text, ElementViewModel element)
    {
        text.Height = double.NaN;
        return new Border { Width = element.Width, Height = element.Height, Child = text, ClipToBounds = true };
    }

    /// <summary>Create a frozen brush from an RRGGBB hex string (black on invalid input).</summary>
    public static Brush BrushFromHex(string hex)
    {
        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
            brush.Freeze();
            return brush;
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException)
        {
            return Brushes.Black;
        }
    }
}
