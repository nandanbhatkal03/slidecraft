using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace slidecraft.Helpers;

/// <summary>
/// XAML markup extension that produces an icon from the Windows icon fonts:
/// "Segoe Fluent Icons" (Windows 11) with "Segoe MDL2 Assets" (Windows 10)
/// as fallback. Usage: <c>Icon="{h:Glyph E74E}"</c> or
/// <c>LargeIcon="{h:Glyph E74E, Size=32}"</c>.
/// </summary>
[MarkupExtensionReturnType(typeof(TextBlock))]
public sealed class GlyphExtension : MarkupExtension
{
    /// <summary>The icon font family with its fallback.</summary>
    public static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    /// <summary>Creates an empty glyph (set <see cref="Code"/>).</summary>
    public GlyphExtension() { }

    /// <summary>Creates a glyph from a hexadecimal code point, e.g. <c>"E74E"</c>.</summary>
    public GlyphExtension(string code) => Code = code;

    /// <summary>Hexadecimal code point of the glyph, e.g. <c>"E74E"</c> (Save).</summary>
    public string Code { get; set; } = "";

    /// <summary>Font size of the glyph in device-independent pixels (16 small, 32 large).</summary>
    public double Size { get; set; } = 16;

    /// <summary>Optional fixed colour (e.g. <c>#C43E1C</c>); by default the glyph inherits the control's foreground.</summary>
    public Brush? Foreground { get; set; }

    /// <summary>Create the glyph as a new <see cref="TextBlock"/> (a fresh instance per use).</summary>
    public override object ProvideValue(IServiceProvider serviceProvider) => Create(Code, Size, Foreground);

    /// <summary>Create a glyph text block from code.</summary>
    public static TextBlock Create(string code, double size = 16, Brush? foreground = null)
    {
        var block = new TextBlock
        {
            Text = char.ConvertFromUtf32(int.Parse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture)),
            FontFamily = IconFont,
            FontSize = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        if (foreground is not null) block.Foreground = foreground;
        return block;
    }
}
