using DocumentFormat.OpenXml.Packaging;
using P = DocumentFormat.OpenXml.Presentation;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Services;

/// <summary>
/// Speaker notes in a .pptx: each slide's notes live in a notes slide part
/// (<c>ppt/notesSlides/notesSlideN.xml</c>) whose body placeholder holds the
/// text, linked to a notes master. PowerPoint requires the notes master,
/// so <see cref="CreateNotesMaster"/> adds a minimal valid one.
/// </summary>
internal static class PptxNotes
{
    private const long NotesWidth = 6858000, NotesHeight = 9144000; // 7.5 × 10 in portrait

    /// <summary>Add a minimal notes master (with its own theme) and register it in the presentation.</summary>
    public static NotesMasterPart CreateNotesMaster(PresentationPart presPart, D.Theme theme)
    {
        var master = presPart.AddNewPart<NotesMasterPart>();
        var themePart = master.AddNewPart<ThemePart>();
        themePart.Theme = (D.Theme)theme.CloneNode(true);
        themePart.Theme.Save();

        master.NotesMaster = new P.NotesMaster(
            new P.CommonSlideData(new P.ShapeTree(
                GroupProperties(),
                new P.GroupShapeProperties(new D.TransformGroup()),
                SlideImagePlaceholder(2),
                BodyPlaceholder(3, "Notes Placeholder 2", null))),
            new P.ColorMap
            {
                Background1 = D.ColorSchemeIndexValues.Light1, Text1 = D.ColorSchemeIndexValues.Dark1,
                Background2 = D.ColorSchemeIndexValues.Light2, Text2 = D.ColorSchemeIndexValues.Dark2,
                Accent1 = D.ColorSchemeIndexValues.Accent1, Accent2 = D.ColorSchemeIndexValues.Accent2,
                Accent3 = D.ColorSchemeIndexValues.Accent3, Accent4 = D.ColorSchemeIndexValues.Accent4,
                Accent5 = D.ColorSchemeIndexValues.Accent5, Accent6 = D.ColorSchemeIndexValues.Accent6,
                Hyperlink = D.ColorSchemeIndexValues.Hyperlink, FollowedHyperlink = D.ColorSchemeIndexValues.FollowedHyperlink
            });
        master.NotesMaster.Save();

        var pres = presPart.Presentation!;
        var list = new P.NotesMasterIdList(new P.NotesMasterId { Id = presPart.GetIdOfPart(master) });
        pres.InsertAfter(list, pres.SlideMasterIdList!);
        return master;
    }

    /// <summary>Attach <paramref name="text"/> as the speaker notes of <paramref name="slidePart"/>.</summary>
    public static void Write(SlidePart slidePart, NotesMasterPart master, string text)
    {
        var notesPart = slidePart.AddNewPart<NotesSlidePart>();
        notesPart.AddPart(slidePart);
        notesPart.AddPart(master);
        notesPart.NotesSlide = new P.NotesSlide(
            new P.CommonSlideData(new P.ShapeTree(
                GroupProperties(),
                new P.GroupShapeProperties(new D.TransformGroup()),
                SlideImagePlaceholder(2),
                BodyPlaceholder(3, "Notes Placeholder 2", text))),
            new P.ColorMapOverride(new D.MasterColorMapping()));
        notesPart.NotesSlide.Save();
    }

    /// <summary>The speaker notes of <paramref name="slidePart"/> (empty when there are none).</summary>
    public static string Read(SlidePart slidePart)
    {
        var tree = slidePart.NotesSlidePart?.NotesSlide?.CommonSlideData?.ShapeTree;
        if (tree is null) return "";
        var body = tree.Elements<P.Shape>().FirstOrDefault(IsNotesBody);
        if (body?.TextBody is null) return "";
        return string.Join("\n", body.TextBody.Elements<D.Paragraph>()
            .Select(p => string.Concat(p.Elements<D.Run>().Select(r => r.Text?.Text ?? ""))));
    }

    private static bool IsNotesBody(P.Shape shape)
    {
        var ph = shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape;
        return ph is not null && (ph.Type?.Value == P.PlaceholderValues.Body || (ph.Type is null && ph.Index?.Value == 1U));
    }

    private static D.RunProperties NotesRunProperties(bool isKannada)
    {
        var rp = new D.RunProperties
        {
            Language = isKannada ? PptxExportService.KannadaLanguageTag : PptxExportService.DefaultLanguageTag
        };
        if (isKannada) rp.Append(new D.ComplexScriptFont { Typeface = PptxExportService.KannadaFont });
        return rp;
    }

    private static P.NonVisualGroupShapeProperties GroupProperties() => new(
        new P.NonVisualDrawingProperties { Id = 1U, Name = "" },
        new P.NonVisualGroupShapeDrawingProperties(),
        new P.ApplicationNonVisualDrawingProperties());

    /// <summary>The slide picture at the top of a notes page (PowerPoint draws the slide into it).</summary>
    private static P.Shape SlideImagePlaceholder(uint id) => new(
        new P.NonVisualShapeProperties(
            new P.NonVisualDrawingProperties { Id = id, Name = "Slide Image Placeholder 1" },
            new P.NonVisualShapeDrawingProperties(new D.ShapeLocks { NoGrouping = true, NoRotation = true, NoChangeAspect = true }),
            new P.ApplicationNonVisualDrawingProperties(new P.PlaceholderShape { Type = P.PlaceholderValues.SlideImage })),
        new P.ShapeProperties(new D.Transform2D(
            new D.Offset { X = NotesWidth / 10, Y = NotesHeight / 12 },
            new D.Extents { Cx = NotesWidth * 8 / 10, Cy = NotesWidth * 8 / 10 * 9 / 16 })));

    /// <summary>The notes body placeholder; <paramref name="text"/> null gives an empty paragraph (for the master).</summary>
    private static P.Shape BodyPlaceholder(uint id, string name, string? text)
    {
        var body = new P.TextBody(new D.BodyProperties(), new D.ListStyle());
        foreach (var line in (text ?? "").Split('\n'))
        {
            var paragraph = new D.Paragraph();
            if (line.Length > 0)
            {
                foreach (var segment in Helpers.ScriptSegmenter.Split(line))
                    paragraph.Append(new D.Run(NotesRunProperties(segment.IsKannada), new D.Text(segment.Text)));
            }
            body.Append(paragraph);
        }

        return new P.Shape(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = name },
                new P.NonVisualShapeDrawingProperties(new D.ShapeLocks { NoGrouping = true }),
                new P.ApplicationNonVisualDrawingProperties(
                    new P.PlaceholderShape { Type = P.PlaceholderValues.Body, Size = P.PlaceholderSizeValues.Quarter, Index = 1U })),
            new P.ShapeProperties(new D.Transform2D(
                new D.Offset { X = NotesWidth / 10, Y = NotesHeight / 2 },
                new D.Extents { Cx = NotesWidth * 8 / 10, Cy = NotesHeight * 4 / 10 })),
            body);
    }
}
