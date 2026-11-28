using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using slidecraft.Helpers;
using slidecraft.Models;
using System.IO;
using P = DocumentFormat.OpenXml.Presentation;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Services;

/// <summary>
/// Exports a <see cref="PresentationModel"/> to a .pptx file using the
/// Open XML SDK. Each save generates a blank package (theme, slide master,
/// slide layout) in code and appends the slides to it.
/// </summary>
public sealed class PptxExportService
{
    /// <summary>
    /// Save <paramref name="model"/> as a .pptx at <paramref name="path"/>.
    /// The deck is written to a temporary file next to the target and then
    /// moved over it, so a failed save never corrupts an existing file.
    /// </summary>
    /// <exception cref="IOException">The target is locked or the folder is not writable.</exception>
    public void Save(PresentationModel model, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var tempPath = Path.Combine(Path.GetDirectoryName(fullPath)!, $".~{Guid.NewGuid():N}.pptx.tmp");
        try
        {
            WriteDeck(model, tempPath);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    /// <summary>Create a fresh package at <paramref name="path"/> and write every slide of <paramref name="model"/>.</summary>
    private static void WriteDeck(PresentationModel model, string path)
    {
        CreateTemplate(path);
        using var doc = PresentationDocument.Open(path, true);
        var presPart = doc.PresentationPart!;
        var layout = presPart.SlideMasterParts.First().SlideLayoutParts.First();

        var presentation = presPart.Presentation
            ?? throw new InvalidOperationException("Template has no Presentation element.");
        presentation.SlideIdList ??= new P.SlideIdList();
        presentation.SlideIdList.RemoveAllChildren();

        foreach (var slide in model.Slides)
        {
            var slidePart = AddSlide(presPart, layout);
            var csd = slidePart.Slide!.CommonSlideData ?? new P.CommonSlideData();
            var tree = csd.ShapeTree ?? new P.ShapeTree();
            uint id = 2;
            foreach (var el in slide.Elements)
            {
                switch (el)
                {
                    case TextElement t:
                        tree.Append(BuildTextBox(t, id++));
                        break;
                    case ImageElement i:
                        tree.Append(BuildPicture(slidePart, i, id++));
                        break;
                }
            }
            ApplyTransition(slidePart.Slide, slide.Transition);
            slidePart.Slide.Save();
        }
        presPart.Presentation.Save();
    }

    // ── Template generation ──────────────────────────────────────────

    /// <summary>Create a minimal valid .pptx with theme, master and layout but no slides.</summary>
    private static void CreateTemplate(string path)
    {
        using var doc = PresentationDocument.Create(path, PresentationDocumentType.Presentation);

        // Presentation part
        var presPart = doc.AddPresentationPart();
        presPart.Presentation = new P.Presentation(
            new P.SlideMasterIdList(),
            new P.SlideIdList(),
            new P.SlideSize { Cx = 12192000, Cy = 6858000, Type = P.SlideSizeValues.Custom },
            new P.NotesSize { Cx = 6858000, Cy = 9144000 });

        // Theme
        var themePart = presPart.AddNewPart<ThemePart>();
        themePart.Theme = CreateTheme();
        themePart.Theme.Save();

        // Slide master
        var masterPart = presPart.AddNewPart<SlideMasterPart>();
        masterPart.AddPart(themePart);

        // Slide layout
        var layoutPart = masterPart.AddNewPart<SlideLayoutPart>();
        layoutPart.SlideLayout = new P.SlideLayout(
            new P.CommonSlideData(new P.ShapeTree(
                new P.NonVisualGroupShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 1U, Name = "" },
                    new P.NonVisualGroupShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.GroupShapeProperties(new D.TransformGroup()))),
            new P.ColorMapOverride(new D.MasterColorMapping()))
        { Type = P.SlideLayoutValues.Blank };
        layoutPart.SlideLayout.Save();

        // Link layout back to master
        layoutPart.AddPart(masterPart);

        // Slide master content
        masterPart.SlideMaster = new P.SlideMaster(
            new P.CommonSlideData(new P.ShapeTree(
                new P.NonVisualGroupShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 1U, Name = "" },
                    new P.NonVisualGroupShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.GroupShapeProperties(new D.TransformGroup()))),
            new P.ColorMap
            {
                Background1 = D.ColorSchemeIndexValues.Light1,
                Text1 = D.ColorSchemeIndexValues.Dark1,
                Background2 = D.ColorSchemeIndexValues.Light2,
                Text2 = D.ColorSchemeIndexValues.Dark2,
                Accent1 = D.ColorSchemeIndexValues.Accent1,
                Accent2 = D.ColorSchemeIndexValues.Accent2,
                Accent3 = D.ColorSchemeIndexValues.Accent3,
                Accent4 = D.ColorSchemeIndexValues.Accent4,
                Accent5 = D.ColorSchemeIndexValues.Accent5,
                Accent6 = D.ColorSchemeIndexValues.Accent6,
                Hyperlink = D.ColorSchemeIndexValues.Hyperlink,
                FollowedHyperlink = D.ColorSchemeIndexValues.FollowedHyperlink
            },
            new P.SlideLayoutIdList(
                new P.SlideLayoutId
                {
                    Id = 2147483649U,
                    RelationshipId = masterPart.GetIdOfPart(layoutPart)
                }));
        masterPart.SlideMaster.Save();

        // Register master in presentation
        presPart.Presentation.SlideMasterIdList!.Append(
            new P.SlideMasterId
            {
                Id = 2147483648U,
                RelationshipId = presPart.GetIdOfPart(masterPart)
            });

        presPart.Presentation.Save();
    }

    /// <summary>Create a minimal Office-compatible theme.</summary>
    private static D.Theme CreateTheme()
    {
        return new D.Theme(
            new D.ThemeElements(
                new D.ColorScheme(
                    new D.Dark1Color(new D.SystemColor { Val = D.SystemColorValues.WindowText, LastColor = "000000" }),
                    new D.Light1Color(new D.SystemColor { Val = D.SystemColorValues.Window, LastColor = "FFFFFF" }),
                    new D.Dark2Color(new D.RgbColorModelHex { Val = "44546A" }),
                    new D.Light2Color(new D.RgbColorModelHex { Val = "E7E6E6" }),
                    new D.Accent1Color(new D.RgbColorModelHex { Val = "4472C4" }),
                    new D.Accent2Color(new D.RgbColorModelHex { Val = "ED7D31" }),
                    new D.Accent3Color(new D.RgbColorModelHex { Val = "A5A5A5" }),
                    new D.Accent4Color(new D.RgbColorModelHex { Val = "FFC000" }),
                    new D.Accent5Color(new D.RgbColorModelHex { Val = "5B9BD5" }),
                    new D.Accent6Color(new D.RgbColorModelHex { Val = "70AD47" }),
                    new D.Hyperlink(new D.RgbColorModelHex { Val = "0563C1" }),
                    new D.FollowedHyperlinkColor(new D.RgbColorModelHex { Val = "954F72" })
                )
                { Name = "Office" },
                new D.FontScheme(
                    new D.MajorFont(
                        new D.LatinFont { Typeface = "Calibri Light" },
                        new D.EastAsianFont { Typeface = "" },
                        new D.ComplexScriptFont { Typeface = "" }),
                    new D.MinorFont(
                        new D.LatinFont { Typeface = "Calibri" },
                        new D.EastAsianFont { Typeface = "" },
                        new D.ComplexScriptFont { Typeface = "" })
                )
                { Name = "Office" },
                new D.FormatScheme(
                    new D.FillStyleList(
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }),
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }),
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor })),
                    new D.LineStyleList(
                        new D.Outline(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor })) { Width = 6350 },
                        new D.Outline(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor })) { Width = 12700 },
                        new D.Outline(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor })) { Width = 19050 }),
                    new D.EffectStyleList(
                        new D.EffectStyle(new D.EffectList()),
                        new D.EffectStyle(new D.EffectList()),
                        new D.EffectStyle(new D.EffectList())),
                    new D.BackgroundFillStyleList(
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }),
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }),
                        new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }))
                )
                { Name = "Office" }
            ))
        { Name = "Office Theme" };
    }

    // ── Slide building ───────────────────────────────────────────────

    /// <summary>Append a new slide to the presentation, linked to the given layout.</summary>
    private static SlidePart AddSlide(PresentationPart presPart, SlideLayoutPart layout)
    {
        var slidePart = presPart.AddNewPart<SlidePart>();
        slidePart.Slide = new P.Slide(
            new P.CommonSlideData(new P.ShapeTree(
                new P.NonVisualGroupShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 1U, Name = "" },
                    new P.NonVisualGroupShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.GroupShapeProperties(new D.TransformGroup()))),
            new P.ColorMapOverride(new D.MasterColorMapping()));
        slidePart.AddPart(layout);

        var pres = presPart.Presentation!;
        var list = pres.SlideIdList ?? pres.InsertAfter(new P.SlideIdList(), pres.SlideMasterIdList!);
        uint next = list.Elements<P.SlideId>().Select(s => s.Id!.Value).DefaultIfEmpty(255U).Max() + 1;
        list.Append(new P.SlideId { Id = next, RelationshipId = presPart.GetIdOfPart(slidePart) });
        return slidePart;
    }

    /// <summary>Build an Open XML text box shape from a <see cref="TextElement"/>.</summary>
    private static P.Shape BuildTextBox(TextElement t, uint id)
    {
        // Split on newlines and emit one paragraph per line
        var paragraphs = new List<D.Paragraph>();
        var lines = t.Text.Split('\n');
        foreach (var line in lines)
        {
            var paragraph = new D.Paragraph();
            foreach (var segment in ScriptSegmenter.Split(line))
                paragraph.Append(new D.Run(BuildRunProperties(t, segment.IsKannada), new D.Text(segment.Text)));
            paragraphs.Add(paragraph);
        }

        var textBody = new P.TextBody(
            new D.BodyProperties { Wrap = D.TextWrappingValues.Square },
            new D.ListStyle());
        foreach (var p in paragraphs) textBody.Append(p);

        return new P.Shape(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = $"TextBox {id}" },
                new P.NonVisualShapeDrawingProperties { TextBox = true },
                new P.ApplicationNonVisualDrawingProperties()),
            new P.ShapeProperties(
                new D.Transform2D(
                    new D.Offset { X = Emu.ToEmu(t.X), Y = Emu.ToEmu(t.Y) },
                    new D.Extents { Cx = Emu.ToEmu(t.Width), Cy = Emu.ToEmu(t.Height) }),
                new D.PresetGeometry(new D.AdjustValueList()) { Preset = D.ShapeTypeValues.Rectangle }),
            textBody);
    }

    /// <summary>Language tag written on runs that contain Kannada script.</summary>
    public const string KannadaLanguageTag = "kn-IN";

    /// <summary>Language tag written on all other runs.</summary>
    public const string DefaultLanguageTag = "en-US";

    /// <summary>Complex-script font used for Kannada runs; ships with Windows 10/11.</summary>
    public const string KannadaFont = "Nirmala UI";

    /// <summary>
    /// Run formatting for one script segment. Kannada runs are tagged
    /// <c>kn-IN</c> and given Nirmala UI as the complex-script font so
    /// PowerPoint shapes and proofs them as Kannada (spec §9.3).
    /// </summary>
    private static D.RunProperties BuildRunProperties(TextElement t, bool isKannada)
    {
        var runProps = new D.RunProperties
        {
            Language = isKannada ? KannadaLanguageTag : DefaultLanguageTag,
            FontSize = (int)(t.FontSize * 100),
            Bold = t.Bold,
            Italic = t.Italic
        };
        // Schema order: solidFill must precede cs.
        runProps.Append(new D.SolidFill(new D.RgbColorModelHex { Val = t.ColorHex }));
        if (isKannada)
            runProps.Append(new D.ComplexScriptFont { Typeface = KannadaFont });
        return runProps;
    }

    /// <summary>Build an Open XML picture shape from an <see cref="ImageElement"/>.</summary>
    private static P.Picture BuildPicture(SlidePart slidePart, ImageElement img, uint id)
    {
        var type = img.Extension.ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => ImagePartType.Jpeg,
            "gif" => ImagePartType.Gif,
            _ => ImagePartType.Png
        };
        var imgPart = slidePart.AddImagePart(type);
        using (var ms = new MemoryStream(img.Data)) imgPart.FeedData(ms);

        return new P.Picture(
            new P.NonVisualPictureProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = $"Picture {id}" },
                new P.NonVisualPictureDrawingProperties(new D.PictureLocks { NoChangeAspect = true }),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.BlipFill(
                new D.Blip { Embed = slidePart.GetIdOfPart(imgPart) },
                new D.Stretch(new D.FillRectangle())),
            new P.ShapeProperties(
                new D.Transform2D(
                    new D.Offset { X = Emu.ToEmu(img.X), Y = Emu.ToEmu(img.Y) },
                    new D.Extents { Cx = Emu.ToEmu(img.Width), Cy = Emu.ToEmu(img.Height) }),
                new D.PresetGeometry(new D.AdjustValueList()) { Preset = D.ShapeTypeValues.Rectangle }));
    }

    /// <summary>Append a transition element to a slide if the type is not None.</summary>
    private static void ApplyTransition(P.Slide slide, TransitionType type)
    {
        if (type == TransitionType.None) return;
        OpenXmlElement effect = type switch
        {
            TransitionType.Fade => new P.FadeTransition(),
            TransitionType.Push => new P.PushTransition { Direction = P.TransitionSlideDirectionValues.Left },
            _ => new P.WipeTransition { Direction = P.TransitionSlideDirectionValues.Right }
        };
        slide.Append(new P.Transition(effect) { Speed = P.TransitionSpeedValues.Medium });
    }
}
