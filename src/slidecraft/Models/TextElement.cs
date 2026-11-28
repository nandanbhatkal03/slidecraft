namespace slidecraft.Models;

/// <summary>
/// A text box element on a slide. Stores the text content and formatting
/// properties (font size, bold, italic, colour).
/// </summary>
public sealed class TextElement : SlideElement
{
    /// <summary>The text content of this text box.</summary>
    public string Text { get; set; } = "";

    /// <summary>Font size in points.</summary>
    public double FontSize { get; set; } = 24;

    /// <summary>Whether the text is bold.</summary>
    public bool Bold { get; set; }

    /// <summary>Whether the text is italic.</summary>
    public bool Italic { get; set; }

    /// <summary>Text colour as a six-character hex string (RRGGBB).</summary>
    public string ColorHex { get; set; } = "000000";

    /// <summary>Whether the text is underlined.</summary>
    public bool Underline { get; set; }

    /// <summary>Whether the text is struck through.</summary>
    public bool Strikethrough { get; set; }

    /// <summary>Latin font name. Kannada falls back to Nirmala UI.</summary>
    public string FontFamily { get; set; } = DefaultBodyFont;

    /// <summary>Horizontal paragraph alignment.</summary>
    public TextAlign Alignment { get; set; } = TextAlign.Left;

    /// <summary>Vertical position of the text inside the box.</summary>
    public VerticalAnchor VerticalAnchor { get; set; } = VerticalAnchor.Top;

    /// <summary>Default font for titles.</summary>
    public const string DefaultHeadingFont = "Calibri Light";

    /// <summary>Default size for text boxes that are not layout placeholders (PowerPoint's default, 18 pt).</summary>
    public const double DefaultFontSize = 18;

    /// <summary>Default font for body text.</summary>
    public const string DefaultBodyFont = "Calibri";
}
