using slidecraft.Helpers;
using slidecraft.Models;
using P = DocumentFormat.OpenXml.Presentation;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Services;

/// <summary>
/// Reads an Open XML text shape into a <see cref="TextElement"/>. Formatting
/// comes from the first run (this editor formats whole text boxes);
/// alignment from the first paragraph; anchor from the body properties.
/// Placeholders (title, subtitle, body) keep their role; a placeholder with
/// no position of its own gets the default position for its role.
/// </summary>
internal static class PptxTextReader
{
    /// <summary>Theme font references PowerPoint writes instead of a font name.</summary>
    private const string MajorFontRef = "+mj-lt", MinorFontRef = "+mn-lt";

    /// <summary>Read <paramref name="shape"/>, or return <c>null</c> if it has no text body.</summary>
    public static TextElement? Read(P.Shape shape)
    {
        var textBody = shape.TextBody;
        if (textBody == null) return null;

        var type = PlaceholderRole(shape);
        var template = type == PlaceholderType.None ? null
            : LayoutFactory.TemplateFor(LayoutFactory.TitleContent, type) ?? LayoutFactory.TemplateFor(LayoutFactory.Title, type);

        var paragraphs = textBody.Elements<D.Paragraph>().ToList();
        var element = new TextElement
        {
            Text = string.Join("\n", paragraphs.Select(p => string.Concat(p.Elements<D.Run>().Select(r => r.Text?.Text ?? "")))),
            IsPlaceholder = type != PlaceholderType.None,
            PlaceholderType = type,
            FontSize = template?.FontSize ?? TextElement.DefaultFontSize,
            FontFamily = template?.FontFamily ?? TextElement.DefaultBodyFont,
            Alignment = template?.Alignment ?? TextAlign.Left,
            VerticalAnchor = template?.Anchor ?? VerticalAnchor.Top
        };

        ReadParagraphFormat(paragraphs.FirstOrDefault(), element);
        ReadRunFormat(paragraphs.SelectMany(p => p.Elements<D.Run>()).FirstOrDefault()?.RunProperties, element);
        if (textBody.BodyProperties?.Anchor?.Value is { } anchor) element.VerticalAnchor = FromAnchor(anchor);
        ReadPosition(shape, element, template);
        return element;
    }

    /// <summary>The placeholder role of a shape, from its &lt;p:ph&gt; element.</summary>
    public static PlaceholderType PlaceholderRole(P.Shape shape)
    {
        var ph = shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape;
        if (ph is null) return PlaceholderType.None;
        var type = ph.Type?.Value;
        if (type == P.PlaceholderValues.Title || type == P.PlaceholderValues.CenteredTitle) return PlaceholderType.Title;
        if (type == P.PlaceholderValues.SubTitle) return PlaceholderType.Subtitle;
        if (type is null || type == P.PlaceholderValues.Body || type == P.PlaceholderValues.Object) return PlaceholderType.Body;
        return PlaceholderType.None; // date, footer, slide number: ordinary text
    }

    private static void ReadParagraphFormat(D.Paragraph? paragraph, TextElement e)
    {
        var align = paragraph?.ParagraphProperties?.Alignment?.Value;
        if (align is null) return;
        if (align == D.TextAlignmentTypeValues.Center) e.Alignment = TextAlign.Center;
        else if (align == D.TextAlignmentTypeValues.Right) e.Alignment = TextAlign.Right;
        else if (align == D.TextAlignmentTypeValues.Justified) e.Alignment = TextAlign.Justify;
        else e.Alignment = TextAlign.Left;
    }

    private static void ReadRunFormat(D.RunProperties? rp, TextElement e)
    {
        if (rp is null) return;
        if (rp.FontSize is not null) e.FontSize = rp.FontSize.Value / 100.0;
        e.Bold = rp.Bold?.Value ?? false;
        e.Italic = rp.Italic?.Value ?? false;
        e.Underline = rp.Underline?.Value is { } u && u != D.TextUnderlineValues.None;
        e.Strikethrough = rp.Strike?.Value is { } s && s != D.TextStrikeValues.NoStrike;
        if (rp.GetFirstChild<D.SolidFill>()?.GetFirstChild<D.RgbColorModelHex>()?.Val?.Value is { } hex)
            e.ColorHex = hex;
        e.FontFamily = rp.GetFirstChild<D.LatinFont>()?.Typeface?.Value switch
        {
            null or "" => e.FontFamily,
            MajorFontRef => TextElement.DefaultHeadingFont,
            MinorFontRef => TextElement.DefaultBodyFont,
            var name => name
        };
    }

    private static void ReadPosition(P.Shape shape, TextElement e, PlaceholderTemplate? template)
    {
        var xfrm = shape.ShapeProperties?.GetFirstChild<D.Transform2D>();
        if (xfrm?.Offset is { } off && xfrm.Extents is { } ext)
        {
            e.X = Emu.ToPoints(off.X!.Value);
            e.Y = Emu.ToPoints(off.Y!.Value);
            e.Width = Emu.ToPoints(ext.Cx!.Value);
            e.Height = Emu.ToPoints(ext.Cy!.Value);
            return;
        }
        // No transform: position is inherited from the layout. Use the default for the role.
        (e.X, e.Y, e.Width, e.Height) = template is null ? (60d, 40d, 840d, 100d)
            : (template.X, template.Y, template.Width, template.Height);
    }

    private static VerticalAnchor FromAnchor(D.TextAnchoringTypeValues anchor) =>
        anchor == D.TextAnchoringTypeValues.Center ? VerticalAnchor.Middle
        : anchor == D.TextAnchoringTypeValues.Bottom ? VerticalAnchor.Bottom
        : VerticalAnchor.Top;
}
