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
/// Open XML SDK. Each save generates a blank package (<see cref="PptxTemplate"/>)
/// and appends the slides: text (<see cref="PptxTextWriter"/>), pictures,
/// transitions and speaker notes (<see cref="PptxNotes"/>). Empty layout
/// placeholders are not written.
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
        PptxTemplate.Create(path);
        using var doc = PresentationDocument.Open(path, true);
        var presPart = doc.PresentationPart!;
        var layout = presPart.SlideMasterParts.First().SlideLayoutParts.First();
        var notesMaster = presPart.NotesMasterPart!;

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
                    case TextElement { IsPlaceholder: true, Text: "" }:
                        break; // empty placeholders exist only in the editor
                    case TextElement t:
                        tree.Append(PptxTextWriter.BuildTextBox(t, id++, slide.Layout));
                        break;
                    case ImageElement i:
                        tree.Append(BuildPicture(slidePart, i, id++));
                        break;
                }
            }
            ApplyTransition(slidePart.Slide, slide.Transition);
            slidePart.Slide.Save();
            if (!string.IsNullOrWhiteSpace(slide.Notes))
                PptxNotes.Write(slidePart, notesMaster, slide.Notes);
        }
        presPart.Presentation.Save();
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

    /// <summary>Language tag written on runs that contain Kannada script.</summary>
    public const string KannadaLanguageTag = "kn-IN";

    /// <summary>Language tag written on all other runs.</summary>
    public const string DefaultLanguageTag = "en-US";

    /// <summary>Complex-script font used for Kannada runs; ships with Windows 10/11.</summary>
    public const string KannadaFont = Helpers.SlideFonts.KannadaSystemFont;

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
