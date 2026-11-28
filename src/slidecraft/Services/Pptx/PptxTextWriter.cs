using slidecraft.Helpers;
using slidecraft.Models;
using P = DocumentFormat.OpenXml.Presentation;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Services;

/// <summary>
/// Builds the Open XML shape for a <see cref="TextElement"/>: position,
/// placeholder role, vertical anchor, paragraph alignment and run
/// formatting (bold, italic, underline, strikethrough, size, colour, Latin
/// font, and Kannada language/font per script run).
/// </summary>
internal static class PptxTextWriter
{
    /// <summary>Build a text shape. Placeholders are written with &lt;p:ph&gt; so PowerPoint treats them as title/subtitle/body.</summary>
    public static P.Shape BuildTextBox(TextElement t, uint id, string slideLayout)
    {
        var textBody = new P.TextBody(
            new D.BodyProperties { Wrap = D.TextWrappingValues.Square, Anchor = Anchor(t.VerticalAnchor) },
            new D.ListStyle());
        foreach (var line in t.Text.Split('\n'))
            textBody.Append(BuildParagraph(t, line));

        return new P.Shape(
            BuildNonVisualProperties(t, id, slideLayout),
            new P.ShapeProperties(
                new D.Transform2D(
                    new D.Offset { X = Emu.ToEmu(t.X), Y = Emu.ToEmu(t.Y) },
                    new D.Extents { Cx = Emu.ToEmu(t.Width), Cy = Emu.ToEmu(t.Height) }),
                new D.PresetGeometry(new D.AdjustValueList()) { Preset = D.ShapeTypeValues.Rectangle }),
            textBody);
    }

    private static P.NonVisualShapeProperties BuildNonVisualProperties(TextElement t, uint id, string slideLayout)
    {
        var appProps = new P.ApplicationNonVisualDrawingProperties();
        var placeholder = PlaceholderShape(t.PlaceholderType, slideLayout);
        if (placeholder is not null) appProps.Append(placeholder);

        return new P.NonVisualShapeProperties(
            new P.NonVisualDrawingProperties { Id = id, Name = $"{ShapeName(t.PlaceholderType)} {id}" },
            placeholder is null
                ? new P.NonVisualShapeDrawingProperties { TextBox = true }
                : new P.NonVisualShapeDrawingProperties(new D.ShapeLocks { NoGrouping = true }),
            appProps);
    }

    /// <summary>One paragraph, split into Kannada / non-Kannada runs.</summary>
    private static D.Paragraph BuildParagraph(TextElement t, string line)
    {
        var paragraph = new D.Paragraph(new D.ParagraphProperties { Alignment = Alignment(t.Alignment) });
        foreach (var segment in ScriptSegmenter.Split(line))
            paragraph.Append(new D.Run(BuildRunProperties(t, segment.IsKannada), new D.Text(segment.Text)));
        return paragraph;
    }

    /// <summary>
    /// Run formatting. Kannada runs are tagged <c>kn-IN</c> with Nirmala UI as
    /// the complex-script font so PowerPoint shapes and proofs them as Kannada.
    /// </summary>
    private static D.RunProperties BuildRunProperties(TextElement t, bool isKannada)
    {
        var runProps = new D.RunProperties
        {
            Language = isKannada ? PptxExportService.KannadaLanguageTag : PptxExportService.DefaultLanguageTag,
            FontSize = (int)Math.Round(t.FontSize * 100),
            Bold = t.Bold,
            Italic = t.Italic
        };
        if (t.Underline) runProps.Underline = D.TextUnderlineValues.Single;
        if (t.Strikethrough) runProps.Strike = D.TextStrikeValues.SingleStrike;

        // Schema order: solidFill, latin, ea, cs.
        runProps.Append(new D.SolidFill(new D.RgbColorModelHex { Val = t.ColorHex }));
        runProps.Append(new D.LatinFont { Typeface = t.FontFamily });
        if (isKannada)
            runProps.Append(new D.ComplexScriptFont { Typeface = PptxExportService.KannadaFont });
        return runProps;
    }

    private static P.PlaceholderShape? PlaceholderShape(PlaceholderType type, string slideLayout) => type switch
    {
        PlaceholderType.Title => new P.PlaceholderShape
        {
            Type = slideLayout == LayoutFactory.Title ? P.PlaceholderValues.CenteredTitle : P.PlaceholderValues.Title
        },
        PlaceholderType.Subtitle => new P.PlaceholderShape { Type = P.PlaceholderValues.SubTitle, Index = 1U },
        PlaceholderType.Body => new P.PlaceholderShape { Index = 1U },
        _ => null
    };

    private static string ShapeName(PlaceholderType type) => type switch
    {
        PlaceholderType.Title => "Title",
        PlaceholderType.Subtitle => "Subtitle",
        PlaceholderType.Body => "Content Placeholder",
        _ => "TextBox"
    };

    private static D.TextAlignmentTypeValues Alignment(TextAlign a) => a switch
    {
        TextAlign.Center => D.TextAlignmentTypeValues.Center,
        TextAlign.Right => D.TextAlignmentTypeValues.Right,
        TextAlign.Justify => D.TextAlignmentTypeValues.Justified,
        _ => D.TextAlignmentTypeValues.Left
    };

    private static D.TextAnchoringTypeValues Anchor(VerticalAnchor a) => a switch
    {
        VerticalAnchor.Middle => D.TextAnchoringTypeValues.Center,
        VerticalAnchor.Bottom => D.TextAnchoringTypeValues.Bottom,
        _ => D.TextAnchoringTypeValues.Top
    };
}
