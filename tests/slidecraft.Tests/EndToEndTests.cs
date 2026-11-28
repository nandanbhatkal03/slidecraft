using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DocumentFormat.OpenXml;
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
/// Scripted end-to-end tests: drive <see cref="MainViewModel"/> through its
/// commands as a user would (with <see cref="FakeDialogService"/> answering
/// the dialogs), save, reopen and compare. Also checks that foreign decks,
/// corrupt, empty and locked files, and cancelled dialogs never crash the app.
/// </summary>
public sealed class EndToEndTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FakeDialogService _dialogs = new();
    private readonly MainViewModel _vm;

    /// <summary>Create a temp folder and a view model wired to the real .pptx service.</summary>
    public EndToEndTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "slidecraft_e2e_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
        _vm = new MainViewModel(new PptxService(), _dialogs);
    }

    /// <summary>Delete the temp folder.</summary>
    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private string TempFile(string name) => Path.Combine(_tempDir, name);

    // ── 1. Build a 3-slide deck through the UI commands, save, reopen, compare ──

    /// <summary>
    /// Slide 1: Title layout, title recoloured, Fade.
    /// Slide 2: text box, italic, 30 pt, green, moved; Push.
    /// Slide 3: embedded PNG; Wipe.
    /// Save → New → Open → every property matches what was built.
    /// </summary>
    [Fact]
    public void ThreeSlideDeck_BuiltThroughCommands_SurvivesSaveAndReopen()
    {
        var pngPath = TempFile("pixel.png");
        File.WriteAllBytes(pngPath, CreatePng(40, 30));

        // Slide 1 — Title layout (a new deck already has one); type a title, leave the subtitle empty
        Assert.Equal(LayoutFactory.Title, _vm.CurrentSlide!.Model.Layout);
        var title = _vm.CurrentSlide.Elements.Single(e => e.PlaceholderType == PlaceholderType.Title);
        title.Text = "Quarterly review";
        _vm.SelectedElement = title;
        _vm.SetColorCommand.Execute("C00000");
        _vm.SetTransitionCommand.Execute(TransitionType.Fade);

        // Slide 2 — formatted text box
        _vm.AddSlideCommand.Execute(null);
        _vm.AddTextBoxCommand.Execute(null);
        var box = _vm.SelectedElement!;
        box.Text = "Formatted text";
        box.X = 150; box.Y = 220;
        _vm.ToggleItalicCommand.Execute(null);
        _vm.SetFontSizeCommand.Execute(30.0);
        _vm.SetColorCommand.Execute("27AE60");
        _vm.SetTransitionCommand.Execute(TransitionType.Push);

        // Slide 3 — image
        _vm.AddSlideCommand.Execute(null);
        _dialogs.ImagePath = pngPath;
        _vm.AddImageCommand.Execute(null);
        _vm.SetTransitionCommand.Execute(TransitionType.Wipe);

        var expected = Clone(_vm.Presentation);
        foreach (var s in expected.Slides) // empty placeholders exist only in the editor
            s.Elements.RemoveAll(e => e is TextElement { IsPlaceholder: true, Text: "" });
        Assert.True(_vm.IsDirty);

        // Save via Save As
        var deckPath = TempFile("e2e.pptx");
        _dialogs.SavePath = deckPath;
        _vm.SaveCommand.Execute(null);
        Assert.Empty(_dialogs.Errors);
        Assert.Contains("Msg_SavedOk", _dialogs.Infos);
        Assert.False(_vm.IsDirty);

        // Start over and reopen
        _vm.NewCommand.Execute(null);
        Assert.Single(_vm.Slides);
        _dialogs.OpenPath = deckPath;
        _vm.OpenCommand.Execute(null);

        Assert.Empty(_dialogs.Errors);
        Assert.DoesNotContain("Msg_SkippedElements", _dialogs.Infos);
        AssertDecksEqual(expected, _vm.Presentation);
        Assert.Equal(
            new[] { TransitionType.Fade, TransitionType.Push, TransitionType.Wipe },
            _vm.Presentation.Slides.Select(s => s.Transition));

        using (var doc = PresentationDocument.Open(deckPath, false))
            Assert.Empty(new OpenXmlValidator().Validate(doc));

        // Harness hook: keep the deck for opening in PowerPoint / LibreOffice by hand.
        if (Environment.GetEnvironmentVariable("SLIDECRAFT_E2E_OUTPUT") is { Length: > 0 } outDir)
        {
            Directory.CreateDirectory(outDir);
            File.Copy(deckPath, Path.Combine(outDir, "e2e.pptx"), overwrite: true);
        }
    }

    // ── 2. Decks created outside this app ────────────────────────────

    /// <summary>
    /// A deck shaped like PowerPoint output (title/body placeholders without
    /// their own position, multi-run paragraphs, a group, a table, a
    /// connector, speaker notes) opens without an exception; the text comes
    /// through and the unsupported parts are counted as skipped.
    /// </summary>
    [Fact]
    public void ForeignStyleDeck_Opens_TextImportedAndUnsupportedSkipped()
    {
        var path = TempFile("foreign.pptx");
        BuildForeignStyleDeck(path);

        _dialogs.OpenPath = path;
        _vm.OpenCommand.Execute(null);

        Assert.Empty(_dialogs.Errors);
        Assert.Contains("Msg_SkippedElements", _dialogs.Infos);
        var texts = _vm.Presentation.Slides[0].Elements.OfType<TextElement>().Select(t => t.Text).ToList();
        Assert.Contains("Quarterly review", texts);
        Assert.Contains("Revenue up 12%", texts);
    }

    /// <summary>
    /// Every .pptx placed in <c>tests/MiniPowerPoint.Tests/Samples/</c> opens
    /// without an unhandled exception and, if it has slides, yields at least
    /// one slide. Passes trivially when the folder is empty or missing.
    /// </summary>
    [Fact]
    public void SampleDecks_FromSamplesFolder_OpenWithoutCrashing()
    {
        foreach (var sample in FindSampleDecks())
        {
            _dialogs.Errors.Clear();
            _dialogs.OpenPath = sample;

            var ex = Record.Exception(() => _vm.OpenCommand.Execute(null));

            Assert.Null(ex);
            Assert.True(_dialogs.Errors.Count == 0, $"Sample '{Path.GetFileName(sample)}' failed to open.");
            Assert.NotEmpty(_vm.Slides);
        }
    }

    // ── 3. Stability: bad files and cancelled dialogs ────────────────

    /// <summary>Corrupt, empty, missing and non-pptx files show a localized error instead of throwing.</summary>
    [Theory]
    [InlineData("corrupt")]
    [InlineData("empty")]
    [InlineData("missing")]
    [InlineData("textfile")]
    public void Open_BadFile_ShowsErrorAndKeepsCurrentDeck(string kind)
    {
        var path = TempFile($"{kind}.pptx");
        switch (kind)
        {
            case "corrupt": File.WriteAllBytes(path, new byte[] { 0x50, 0x4B, 0x03, 0x04, 1, 2, 3, 4, 5 }); break;
            case "empty": File.WriteAllBytes(path, Array.Empty<byte>()); break;
            case "textfile": File.WriteAllText(path, "not a presentation"); break;
        }
        var before = _vm.Presentation;

        _dialogs.OpenPath = path;
        var ex = Record.Exception(() => _vm.OpenCommand.Execute(null));

        Assert.Null(ex);
        Assert.Equal(new[] { "Msg_OpenFailed" }, _dialogs.Errors);
        Assert.Same(before, _vm.Presentation);
    }

    /// <summary>A file locked by another process cannot be opened; the user gets an error, not a crash.</summary>
    [Fact]
    public void Open_LockedFile_ShowsError()
    {
        var path = TempFile("locked.pptx");
        new PptxService().Save(SimpleDeck("x"), path);

        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            _dialogs.OpenPath = path;
            var ex = Record.Exception(() => _vm.OpenCommand.Execute(null));
            Assert.Null(ex);
        }
        Assert.Equal(new[] { "Msg_OpenFailed" }, _dialogs.Errors);
    }

    /// <summary>Saving over a locked file reports an error, stays dirty, and leaves the existing file intact.</summary>
    [Fact]
    public void Save_OverLockedFile_ShowsErrorAndPreservesOriginal()
    {
        var path = TempFile("locked-target.pptx");
        new PptxService().Save(SimpleDeck("original"), path);
        var originalBytes = File.ReadAllBytes(path);

        _vm.AddTextBoxCommand.Execute(null);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            _dialogs.SavePath = path;
            var ex = Record.Exception(() => _vm.SaveAsCommand.Execute(null));
            Assert.Null(ex);
        }

        Assert.Equal(new[] { "Msg_SaveFailed" }, _dialogs.Errors);
        Assert.True(_vm.IsDirty);
        Assert.Equal(originalBytes, File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(_tempDir)); // no temp file left behind
    }

    /// <summary>Cancelling the Open, Save, Image dialogs and the save prompt changes nothing.</summary>
    [Fact]
    public void CancelledDialogs_ChangeNothing()
    {
        _vm.AddTextBoxCommand.Execute(null);
        var deck = _vm.Presentation;
        int slides = _vm.Slides.Count, elements = _vm.CurrentSlide!.Elements.Count;

        _dialogs.ConfirmAnswer = null;             // Cancel on "Save changes?"
        _vm.NewCommand.Execute(null);
        _vm.OpenCommand.Execute(null);
        _dialogs.SavePath = null;                  // Cancel on Save As
        _vm.SaveCommand.Execute(null);
        _dialogs.ImagePath = null;                 // Cancel on Insert Image
        _vm.AddImageCommand.Execute(null);

        Assert.Same(deck, _vm.Presentation);
        Assert.Equal(slides, _vm.Slides.Count);
        Assert.Equal(elements, _vm.CurrentSlide!.Elements.Count);
        Assert.True(_vm.IsDirty);
        Assert.Empty(_dialogs.Errors);
        Assert.Equal(2, _dialogs.Confirms.Count);
    }

    /// <summary>Inserting a file that is not a valid image shows an error instead of throwing.</summary>
    [Fact]
    public void AddImage_InvalidImageFile_ShowsError()
    {
        var path = TempFile("fake.png");
        File.WriteAllText(path, "not an image");
        _dialogs.ImagePath = path;

        var ex = Record.Exception(() => _vm.AddImageCommand.Execute(null));

        Assert.Null(ex);
        Assert.Equal(new[] { "Msg_OpenFailed" }, _dialogs.Errors);
        Assert.DoesNotContain(_vm.CurrentSlide!.Elements, e => e.IsImage);
    }

    // ── Helpers ──────────────────────────────────────────────────────

    /// <summary>Compare two decks element by element (positions within 1 pt, image bytes exact).</summary>
    private static void AssertDecksEqual(PresentationModel expected, PresentationModel actual)
    {
        Assert.Equal(expected.Slides.Count, actual.Slides.Count);
        for (int s = 0; s < expected.Slides.Count; s++)
        {
            var (es, acts) = (expected.Slides[s], actual.Slides[s]);
            Assert.Equal(es.Transition, acts.Transition);
            Assert.Equal(es.Elements.Count, acts.Elements.Count);
            for (int i = 0; i < es.Elements.Count; i++)
            {
                var (e, a) = (es.Elements[i], acts.Elements[i]);
                Assert.Equal(e.GetType(), a.GetType());
                Assert.Equal(e.X, a.X, 1.0);
                Assert.Equal(e.Y, a.Y, 1.0);
                Assert.Equal(e.Width, a.Width, 1.0);
                Assert.Equal(e.Height, a.Height, 1.0);
                if (e is TextElement et && a is TextElement at)
                {
                    Assert.Equal(et.Text, at.Text);
                    Assert.Equal(et.FontSize, at.FontSize, 0.1);
                    Assert.Equal(et.Bold, at.Bold);
                    Assert.Equal(et.Italic, at.Italic);
                    Assert.Equal(et.ColorHex, at.ColorHex, ignoreCase: true);
                }
                if (e is ImageElement ei && a is ImageElement ai)
                {
                    Assert.Equal(ei.Data, ai.Data);
                    Assert.Equal(ei.Extension, ai.Extension);
                }
            }
        }
    }

    /// <summary>Deep copy via the same JSON snapshot mechanism the undo stack uses.</summary>
    private static PresentationModel Clone(PresentationModel m) =>
        System.Text.Json.JsonSerializer.Deserialize<PresentationModel>(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(m))!;

    private static PresentationModel SimpleDeck(string text)
    {
        var deck = new PresentationModel();
        deck.Slides.Add(new SlideModel());
        deck.Slides[0].Elements.Add(new TextElement { Text = text, X = 10, Y = 10, Width = 200, Height = 40 });
        return deck;
    }

    /// <summary>Encode a solid-colour PNG of the given pixel size.</summary>
    private static byte[] CreatePng(int width, int height)
    {
        var pixels = Enumerable.Repeat((byte)0x80, width * height * 4).ToArray();
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    /// <summary>Sample decks from tests/MiniPowerPoint.Tests/Samples (found by walking up from the test binaries).</summary>
    private static IEnumerable<string> FindSampleDecks()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var samples = Path.Combine(dir.FullName, "tests", "MiniPowerPoint.Tests", "Samples");
            if (Directory.Exists(samples))
                return Directory.GetFiles(samples, "*.pptx");
        }
        return Array.Empty<string>();
    }

    /// <summary>
    /// Start from a deck this app wrote, then rewrite slide 1 the way
    /// PowerPoint does: placeholders that inherit position from the layout,
    /// several runs per paragraph, and content this app does not support.
    /// </summary>
    private static void BuildForeignStyleDeck(string path)
    {
        new PptxService().Save(SimpleDeck("placeholder"), path);

        using var doc = PresentationDocument.Open(path, true);
        var slidePart = doc.PresentationPart!.SlideParts.First();
        var tree = slidePart.Slide!.CommonSlideData!.ShapeTree!;
        foreach (var shape in tree.Elements<P.Shape>().ToList()) shape.Remove();

        tree.Append(
            PlaceholderShape(2, P.PlaceholderValues.Title, new D.Run(new D.Text("Quarterly review"))),
            PlaceholderShape(3, P.PlaceholderValues.Body,
                new D.Run(new D.RunProperties { Bold = true }, new D.Text("Revenue ")),
                new D.Run(new D.Text("up 12%"))),
            new P.GroupShape(
                new P.NonVisualGroupShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 4U, Name = "Group 4" },
                    new P.NonVisualGroupShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.GroupShapeProperties()),
            new P.GraphicFrame(
                new P.NonVisualGraphicFrameProperties(
                    new P.NonVisualDrawingProperties { Id = 5U, Name = "Table 5" },
                    new P.NonVisualGraphicFrameDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.Transform(new D.Offset { X = 0, Y = 0 }, new D.Extents { Cx = 100, Cy = 100 }),
                new D.Graphic(new D.GraphicData { Uri = "http://schemas.openxmlformats.org/drawingml/2006/table" })),
            new P.ConnectionShape(
                new P.NonVisualConnectionShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 6U, Name = "Connector 6" },
                    new P.NonVisualConnectorShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.ShapeProperties()));

        var notes = slidePart.AddNewPart<NotesSlidePart>();
        notes.NotesSlide = new P.NotesSlide(new P.CommonSlideData(new P.ShapeTree(
            new P.NonVisualGroupShapeProperties(
                new P.NonVisualDrawingProperties { Id = 1U, Name = "" },
                new P.NonVisualGroupShapeDrawingProperties(),
                new P.ApplicationNonVisualDrawingProperties()),
            new P.GroupShapeProperties())));
        slidePart.Slide.Save();
    }

    private static P.Shape PlaceholderShape(uint id, P.PlaceholderValues type, params OpenXmlElement[] runs) =>
        new(
            new P.NonVisualShapeProperties(
                new P.NonVisualDrawingProperties { Id = id, Name = $"Placeholder {id}" },
                new P.NonVisualShapeDrawingProperties(),
                new P.ApplicationNonVisualDrawingProperties(new P.PlaceholderShape { Type = type })),
            new P.ShapeProperties(), // no xfrm: position comes from the layout
            new P.TextBody(new D.BodyProperties(), new D.ListStyle(), new D.Paragraph(runs)));
}
