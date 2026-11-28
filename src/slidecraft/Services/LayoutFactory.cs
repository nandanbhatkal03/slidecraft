using slidecraft.Models;

namespace slidecraft.Services;

/// <summary>Position and formatting of one placeholder in a slide layout (960 × 540 pt slide).</summary>
/// <param name="Type">Placeholder role.</param>
/// <param name="X">Left edge in points.</param>
/// <param name="Y">Top edge in points.</param>
/// <param name="Width">Width in points.</param>
/// <param name="Height">Height in points.</param>
/// <param name="FontSize">Default font size in points.</param>
/// <param name="FontFamily">Default Latin font.</param>
/// <param name="Alignment">Paragraph alignment.</param>
/// <param name="Anchor">Vertical anchor of the text.</param>
public sealed record PlaceholderTemplate(
    PlaceholderType Type, double X, double Y, double Width, double Height,
    double FontSize, string FontFamily, TextAlign Alignment, VerticalAnchor Anchor);

/// <summary>
/// The slide layouts (Title Slide, Title and Content, Blank) and the
/// placeholders each one adds, positioned as in PowerPoint's default
/// 16:9 template.
/// </summary>
public static class LayoutFactory
{
    /// <summary>Layout key of the Title Slide layout.</summary>
    public const string Title = "Title";

    /// <summary>Layout key of the Title and Content layout.</summary>
    public const string TitleContent = "TitleContent";

    /// <summary>Layout key of the Blank layout.</summary>
    public const string Blank = "Blank";

    private static readonly IReadOnlyList<PlaceholderTemplate> TitleSlide = new[]
    {
        new PlaceholderTemplate(PlaceholderType.Title, 120, 88, 720, 190, 60,
            TextElement.DefaultHeadingFont, TextAlign.Center, VerticalAnchor.Bottom),
        new PlaceholderTemplate(PlaceholderType.Subtitle, 120, 282, 720, 132, 24,
            TextElement.DefaultBodyFont, TextAlign.Center, VerticalAnchor.Top)
    };

    private static readonly IReadOnlyList<PlaceholderTemplate> TitleAndContent = new[]
    {
        new PlaceholderTemplate(PlaceholderType.Title, 66, 29, 828, 105, 44,
            TextElement.DefaultHeadingFont, TextAlign.Left, VerticalAnchor.Middle),
        new PlaceholderTemplate(PlaceholderType.Body, 66, 134, 828, 352, 28,
            TextElement.DefaultBodyFont, TextAlign.Left, VerticalAnchor.Top)
    };

    /// <summary>Normalise a layout key (unknown or null keys become <see cref="Blank"/>).</summary>
    public static string Normalize(string? layoutKey) =>
        layoutKey is Title or TitleContent ? layoutKey : Blank;

    /// <summary>The placeholders of a layout (empty for Blank).</summary>
    public static IReadOnlyList<PlaceholderTemplate> Templates(string? layoutKey) => Normalize(layoutKey) switch
    {
        Title => TitleSlide,
        TitleContent => TitleAndContent,
        _ => Array.Empty<PlaceholderTemplate>()
    };

    /// <summary>The template for a placeholder role in a layout, or <c>null</c>.</summary>
    public static PlaceholderTemplate? TemplateFor(string? layoutKey, PlaceholderType type) =>
        type == PlaceholderType.None ? null : Templates(layoutKey).FirstOrDefault(t => t.Type == type);

    /// <summary>Set the slide's layout and add that layout's placeholders.</summary>
    /// <param name="slide">The slide model to populate.</param>
    /// <param name="layoutKey">One of <c>"Title"</c>, <c>"TitleContent"</c> or <c>"Blank"</c>.</param>
    public static void Apply(SlideModel slide, string? layoutKey)
    {
        slide.Layout = Normalize(layoutKey);
        foreach (var template in Templates(slide.Layout))
            slide.Elements.Add(Create(template));
    }

    /// <summary>Create a new empty placeholder from a template (shows "Click to add …" in the editor only).</summary>
    public static TextElement Create(PlaceholderTemplate t) => new()
    {
        IsPlaceholder = true,
        PlaceholderType = t.Type,
        X = t.X, Y = t.Y, Width = t.Width, Height = t.Height,
        FontSize = t.FontSize,
        FontFamily = t.FontFamily,
        Alignment = t.Alignment,
        VerticalAnchor = t.Anchor,
        Text = "" // empty: the editor shows the localized prompt until the user types
    };

    /// <summary>Resource key of the prompt shown in an empty placeholder of the given role.</summary>
    public static string PromptKey(PlaceholderType type) => type switch
    {
        PlaceholderType.Title => "Str_ClickToAddTitle",
        PlaceholderType.Subtitle => "Str_ClickToAddSubtitle",
        _ => "Str_ClickToAddText"
    };
}
