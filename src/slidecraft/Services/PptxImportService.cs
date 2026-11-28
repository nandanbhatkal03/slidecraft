using DocumentFormat.OpenXml.Packaging;
using slidecraft.Helpers;
using slidecraft.Models;
using System.IO;
using P = DocumentFormat.OpenXml.Presentation;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Services;

/// <summary>
/// Imports a .pptx file into a <see cref="PresentationModel"/> using the
/// Open XML SDK: text shapes (<see cref="PptxTextReader"/>), pictures,
/// transitions and speaker notes (<see cref="PptxNotes"/>). Unsupported
/// shapes (charts, SmartArt, tables, groups) are skipped and counted.
/// </summary>
public sealed class PptxImportService
{
    /// <summary>Open the .pptx at <paramref name="path"/> and convert it to a model.</summary>
    /// <returns>The model and the number of unsupported elements that were skipped.</returns>
    /// <exception cref="IOException">The file is locked or missing.</exception>
    /// <exception cref="DocumentFormat.OpenXml.Packaging.OpenXmlPackageException">The file is not a valid package.</exception>
    public (PresentationModel Model, int SkippedCount) Open(string path)
    {
        var model = new PresentationModel { FilePath = path };
        int skipped = 0;

        using var doc = PresentationDocument.Open(path, false);
        var presPart = doc.PresentationPart;
        if (presPart is null) return (model, skipped);
        var slideIdList = presPart.Presentation?.SlideIdList;
        if (slideIdList is null) return (model, skipped);

        foreach (var slideId in slideIdList.Elements<P.SlideId>())
        {
            var relId = slideId.RelationshipId!.Value!;
            var slidePart = (SlidePart)presPart.GetPartById(relId);
            var slideModel = new SlideModel();

            var shapeTree = slidePart.Slide?.CommonSlideData?.ShapeTree;
            if (shapeTree != null)
            {
                foreach (var child in shapeTree.ChildElements)
                {
                    switch (child)
                    {
                        case P.Shape shape:
                            var textEl = PptxTextReader.Read(shape);
                            if (textEl != null)
                                slideModel.Elements.Add(textEl);
                            else
                                skipped++;
                            break;

                        case P.Picture pic:
                            var imgEl = ReadPicture(slidePart, pic);
                            if (imgEl != null)
                                slideModel.Elements.Add(imgEl);
                            else
                                skipped++;
                            break;

                        case P.NonVisualGroupShapeProperties:
                        case P.GroupShapeProperties:
                            // Expected structural elements — not skipped
                            break;

                        default:
                            // Charts, SmartArt, tables, group shapes, etc.
                            skipped++;
                            break;
                    }
                }
            }

            // Read transition, notes and the layout implied by the placeholders
            var transition = slidePart.Slide?.GetFirstChild<P.Transition>();
            if (transition != null)
                slideModel.Transition = ReadTransition(transition);
            slideModel.Notes = PptxNotes.Read(slidePart);
            slideModel.Layout = InferLayout(slideModel, shapeTree);

            model.Slides.Add(slideModel);
        }

        return (model, skipped);
    }

    // ── Pictures ─────────────────────────────────────────────────────

    /// <summary>Read a <see cref="P.Picture"/> into an <see cref="ImageElement"/>.</summary>
    private static ImageElement? ReadPicture(SlidePart slidePart, P.Picture pic)
    {
        try
        {
            var blip = pic.BlipFill?.Blip;
            if (blip?.Embed?.Value is not string embedId) return null;

            var imagePart = (ImagePart)slidePart.GetPartById(embedId);
            byte[] data;
            using (var stream = imagePart.GetStream())
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                data = ms.ToArray();
            }

            // Determine extension from content type
            string ext = imagePart.ContentType switch
            {
                "image/jpeg" => "jpg",
                "image/gif" => "gif",
                _ => "png"
            };

            // Read position
            double x = 100, y = 100, w = 400, h = 300;
            var xfrm = pic.ShapeProperties?.GetFirstChild<D.Transform2D>();
            if (xfrm != null)
            {
                if (xfrm.Offset is { } off)
                {
                    x = Emu.ToPoints(off.X!.Value);
                    y = Emu.ToPoints(off.Y!.Value);
                }
                if (xfrm.Extents is { } ext2)
                {
                    w = Emu.ToPoints(ext2.Cx!.Value);
                    h = Emu.ToPoints(ext2.Cy!.Value);
                }
            }

            return new ImageElement
            {
                Data = data,
                Extension = ext,
                X = x, Y = y,
                Width = w, Height = h
            };
        }
        catch
        {
            return null;
        }
    }

    // ── Layout ───────────────────────────────────────────────────────

    /// <summary>
    /// Guess the layout from the placeholders found (used by Reset). A centred
    /// title (ctrTitle) or a subtitle means Title Slide, even when its other
    /// placeholder was left empty and therefore not saved.
    /// </summary>
    private static string InferLayout(SlideModel slide, P.ShapeTree? shapeTree)
    {
        var roles = slide.Elements.Select(e => e.PlaceholderType).ToHashSet();
        var centredTitle = shapeTree?.Elements<P.Shape>().Any(s =>
            s.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.PlaceholderShape?.Type?.Value
                == P.PlaceholderValues.CenteredTitle) == true;
        if (centredTitle || roles.Contains(PlaceholderType.Subtitle)) return LayoutFactory.Title;
        if (roles.Contains(PlaceholderType.Title) || roles.Contains(PlaceholderType.Body)) return LayoutFactory.TitleContent;
        return LayoutFactory.Blank;
    }

    // ── Transitions ──────────────────────────────────────────────────

    /// <summary>Map an Open XML transition element to our enum.</summary>
    private static TransitionType ReadTransition(P.Transition transition)
    {
        if (transition.GetFirstChild<P.FadeTransition>() != null)
            return TransitionType.Fade;
        if (transition.GetFirstChild<P.PushTransition>() != null)
            return TransitionType.Push;
        if (transition.GetFirstChild<P.WipeTransition>() != null)
            return TransitionType.Wipe;
        return TransitionType.None;
    }
}
