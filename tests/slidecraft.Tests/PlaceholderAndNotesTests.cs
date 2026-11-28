using System.IO;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using slidecraft.Models;
using slidecraft.Services;
using slidecraft.ViewModels;
using Xunit;
using D = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;

namespace slidecraft.Tests;

/// <summary>
/// Stage 3: layout placeholders, the new text properties (underline,
/// strikethrough, font, alignment, vertical anchor) and speaker notes,
/// each round-tripped through .pptx and checked with OpenXmlValidator.
/// </summary>
public sealed class PlaceholderAndNotesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly PptxService _pptx = new();

    /// <summary>Create a temp folder.</summary>
    public PlaceholderAndNotesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "slidecraft_s3_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>Delete the temp folder.</summary>
    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private string TempFile(string name) => Path.Combine(_tempDir, name);

    private PresentationModel RoundTrip(PresentationModel model, string name = "deck.pptx")
    {
        var path = TempFile(name);
        _pptx.Save(model, path);
        using (var doc = PresentationDocument.Open(path, false))
            Assert.Empty(new OpenXmlValidator().Validate(doc));
        if (Environment.GetEnvironmentVariable("SLIDECRAFT_E2E_OUTPUT") is { Length: > 0 } outDir)
        {
            Directory.CreateDirectory(outDir);
            File.Copy(path, Path.Combine(outDir, name), overwrite: true);
        }
        return _pptx.Open(path).Model;
    }

    private static PresentationModel Deck(params SlideElement[] elements)
    {
        var deck = new PresentationModel();
        var slide = new SlideModel();
        slide.Elements.AddRange(elements);
        deck.Slides.Add(slide);
        return deck;
    }

    // ── Layouts and placeholders ─────────────────────────────────────

    /// <summary>A new presentation has one Title Slide with an empty title and subtitle at PowerPoint's positions.</summary>
    [Fact]
    public void NewPresentation_IsOneTitleSlide_WithEmptyPlaceholders()
    {
        var vm = new MainViewModel(new PptxService(), new FakeDialogService());

        var slide = Assert.Single(vm.Slides);
        Assert.Equal(LayoutFactory.Title, slide.Model.Layout);
        var title = slide.Elements.Single(e => e.PlaceholderType == PlaceholderType.Title);
        var subtitle = slide.Elements.Single(e => e.PlaceholderType == PlaceholderType.Subtitle);
        Assert.True(title.IsEmptyPlaceholder && subtitle.IsEmptyPlaceholder);
        Assert.Equal((120d, 88d, 720d, 190d, 60d), (title.X, title.Y, title.Width, title.Height, title.FontSize));
        Assert.Equal((TextAlign.Center, VerticalAnchor.Bottom, "Calibri Light"), (title.Alignment, title.VerticalAnchor, title.FontFamily));
        Assert.Equal((120d, 282d, 720d, 132d, 24d), (subtitle.X, subtitle.Y, subtitle.Width, subtitle.Height, subtitle.FontSize));
        Assert.Equal((TextAlign.Center, VerticalAnchor.Top), (subtitle.Alignment, subtitle.VerticalAnchor));
        Assert.False(vm.IsDirty);
    }

    /// <summary>Title and Content places a 44 pt title and a 28 pt body as specified.</summary>
    [Fact]
    public void TitleAndContent_Geometry()
    {
        var slide = new SlideModel();
        LayoutFactory.Apply(slide, LayoutFactory.TitleContent);

        var title = Assert.IsType<TextElement>(slide.Elements[0]);
        var body = Assert.IsType<TextElement>(slide.Elements[1]);
        Assert.Equal((66d, 29d, 828d, 105d, 44d, TextAlign.Left, VerticalAnchor.Middle),
            (title.X, title.Y, title.Width, title.Height, title.FontSize, title.Alignment, title.VerticalAnchor));
        Assert.Equal((66d, 134d, 828d, 352d, 28d, TextAlign.Left, "Calibri"),
            (body.X, body.Y, body.Width, body.Height, body.FontSize, body.Alignment, body.FontFamily));
    }

    /// <summary>Typing into a placeholder makes it ordinary content; deleting the text brings the prompt back.</summary>
    [Fact]
    public void Placeholder_TypingFillsIt_ClearingEmptiesIt()
    {
        var e = new ElementViewModel(LayoutFactory.Create(LayoutFactory.Templates(LayoutFactory.Title)[0]));
        Assert.True(e.IsEmptyPlaceholder);

        e.Text = "Hello";
        Assert.False(e.IsEmptyPlaceholder);

        e.Text = "";
        Assert.True(e.IsEmptyPlaceholder);
        Assert.Equal("Str_ClickToAddTitle", e.PromptKey);
    }

    /// <summary>Empty placeholders are not exported; filled ones are, and come back as placeholders of the same role.</summary>
    [Fact]
    public void Export_SkipsEmptyPlaceholders_KeepsFilledOnesWithRole()
    {
        var slide = new SlideModel();
        LayoutFactory.Apply(slide, LayoutFactory.Title);
        ((TextElement)slide.Elements[0]).Text = "Quarterly review"; // title typed, subtitle left empty
        var deck = new PresentationModel();
        deck.Slides.Add(slide);

        var loaded = RoundTrip(deck, "placeholders.pptx").Slides[0];

        var title = Assert.IsType<TextElement>(Assert.Single(loaded.Elements));
        Assert.Equal("Quarterly review", title.Text);
        Assert.True(title.IsPlaceholder);
        Assert.Equal(PlaceholderType.Title, title.PlaceholderType);
        Assert.Equal(LayoutFactory.Title, loaded.Layout);
        Assert.Equal((120d, 88d), (title.X, title.Y));
    }

    // ── New text properties ──────────────────────────────────────────

    /// <summary>Underline, strikethrough and the Latin font survive save and reopen.</summary>
    [Fact]
    public void RoundTrip_UnderlineStrikethroughFont()
    {
        var loaded = RoundTrip(Deck(new TextElement
        {
            Text = "Styled", X = 10, Y = 10, Width = 300, Height = 50,
            Underline = true, Strikethrough = true, FontFamily = "Georgia"
        }));

        var t = Assert.IsType<TextElement>(loaded.Slides[0].Elements[0]);
        Assert.True(t.Underline);
        Assert.True(t.Strikethrough);
        Assert.Equal("Georgia", t.FontFamily);
    }

    /// <summary>Plain text stays without underline and strikethrough.</summary>
    [Fact]
    public void RoundTrip_NoDecorations_StayOff()
    {
        var t = Assert.IsType<TextElement>(RoundTrip(Deck(new TextElement { Text = "Plain", Width = 100, Height = 40 }))
            .Slides[0].Elements[0]);
        Assert.False(t.Underline || t.Strikethrough);
    }

    /// <summary>Every paragraph alignment survives save and reopen.</summary>
    [Theory]
    [InlineData(TextAlign.Left)]
    [InlineData(TextAlign.Center)]
    [InlineData(TextAlign.Right)]
    [InlineData(TextAlign.Justify)]
    public void RoundTrip_Alignment(TextAlign alignment)
    {
        var loaded = RoundTrip(Deck(new TextElement { Text = "a\nb", Width = 200, Height = 80, Alignment = alignment }));
        Assert.Equal(alignment, ((TextElement)loaded.Slides[0].Elements[0]).Alignment);
    }

    /// <summary>Every vertical anchor survives save and reopen.</summary>
    [Theory]
    [InlineData(VerticalAnchor.Top)]
    [InlineData(VerticalAnchor.Middle)]
    [InlineData(VerticalAnchor.Bottom)]
    public void RoundTrip_VerticalAnchor(VerticalAnchor anchor)
    {
        var loaded = RoundTrip(Deck(new TextElement { Text = "x", Width = 200, Height = 80, VerticalAnchor = anchor }));
        Assert.Equal(anchor, ((TextElement)loaded.Slides[0].Elements[0]).VerticalAnchor);
    }

    /// <summary>The .pptx carries the formatting in the standard places PowerPoint reads.</summary>
    [Fact]
    public void Export_WritesStandardOpenXmlAttributes()
    {
        var path = TempFile("xml.pptx");
        _pptx.Save(Deck(new TextElement
        {
            Text = "x", Width = 100, Height = 40, Underline = true, Strikethrough = true,
            FontFamily = "Georgia", Alignment = TextAlign.Right, VerticalAnchor = VerticalAnchor.Bottom
        }), path);

        using var doc = PresentationDocument.Open(path, false);
        var shape = doc.PresentationPart!.SlideParts.Single().Slide!.Descendants<P.Shape>().Single();
        var run = shape.Descendants<D.Run>().Single().RunProperties!;
        Assert.Equal(D.TextUnderlineValues.Single, run.Underline!.Value);
        Assert.Equal(D.TextStrikeValues.SingleStrike, run.Strike!.Value);
        Assert.Equal("Georgia", run.GetFirstChild<D.LatinFont>()!.Typeface!.Value);
        Assert.Equal(D.TextAlignmentTypeValues.Right, shape.Descendants<D.ParagraphProperties>().Single().Alignment!.Value);
        Assert.Equal(D.TextAnchoringTypeValues.Bottom, shape.TextBody!.BodyProperties!.Anchor!.Value);
    }

    // ── Notes ────────────────────────────────────────────────────────

    /// <summary>Speaker notes (multi-line, with Kannada) are saved to notes slides and read back.</summary>
    [Fact]
    public void RoundTrip_Notes()
    {
        var deck = Deck(new TextElement { Text = "Slide one", Width = 300, Height = 50 });
        deck.Slides[0].Notes = "First point\nಎರಡನೆಯ ಅಂಶ";
        deck.Slides.Add(new SlideModel()); // a slide without notes

        var loaded = RoundTrip(deck, "notes.pptx");

        Assert.Equal("First point\nಎರಡನೆಯ ಅಂಶ", loaded.Slides[0].Notes);
        Assert.Equal("", loaded.Slides[1].Notes);
    }

    /// <summary>Only slides with notes get a notes slide; the deck has a notes master.</summary>
    [Fact]
    public void Export_NotesParts()
    {
        var deck = Deck();
        deck.Slides[0].Notes = "Remember";
        deck.Slides.Add(new SlideModel());
        var path = TempFile("parts.pptx");
        _pptx.Save(deck, path);

        using var doc = PresentationDocument.Open(path, false);
        var pres = doc.PresentationPart!;
        Assert.NotNull(pres.NotesMasterPart);
        Assert.NotNull(pres.Presentation!.NotesMasterIdList);
        var slides = pres.Presentation.SlideIdList!.Elements<P.SlideId>()
            .Select(id => (SlidePart)pres.GetPartById(id.RelationshipId!.Value!)).ToList();
        Assert.NotNull(slides[0].NotesSlidePart);
        Assert.Null(slides[1].NotesSlidePart);
    }
}
