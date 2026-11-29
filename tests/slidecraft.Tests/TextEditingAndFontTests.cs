using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using slidecraft.Controls;
using slidecraft.Helpers;
using slidecraft.Models;
using slidecraft.Services;
using slidecraft.ViewModels;
using Xunit;
using D = DocumentFormat.OpenXml.Drawing;

namespace slidecraft.Tests;

/// <summary>
/// Inline text editing (commit to the model, dirty flag, undo, shortcut
/// isolation), Kannada save/open round trips, per-script run tagging, and the
/// font fallback resources.
/// </summary>
public sealed class TextEditingAndFontTests : IDisposable
{
    private const string Kannada = "ನಮಸ್ಕಾರ ಜಗತ್ತು";

    private readonly FakeDialogService _dialogs = new();
    private readonly MainViewModel _vm;
    private readonly string _tempDir;

    /// <summary>A new deck (Title Slide layout with empty title and subtitle placeholders).</summary>
    public TextEditingAndFontTests()
    {
        _vm = new MainViewModel(new PptxService(), _dialogs);
        _tempDir = Path.Combine(Path.GetTempPath(), "slidecraft_text_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>Remove the temporary folder.</summary>
    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch (IOException) { }
    }

    private ElementViewModel Placeholder(PlaceholderType type) =>
        _vm.CurrentSlide!.Elements.Single(e => e.PlaceholderType == type);

    // ── Committing typed text ────────────────────────────────────────

    /// <summary>Typing into an empty placeholder writes the model, marks the deck dirty and ends the "empty" state.</summary>
    [Fact]
    public void UpdateElementText_IntoEmptyPlaceholder_UpdatesModelAndMarksDirty()
    {
        var title = Placeholder(PlaceholderType.Title);
        _vm.IsDirty = false;
        Assert.True(title.IsEmptyPlaceholder);

        var changed = _vm.UpdateElementText(title, "Hello", pushUndo: true);

        Assert.True(changed);
        Assert.Equal("Hello", title.Text);
        Assert.Equal("Hello", ((TextElement)title.Model).Text);
        Assert.True(_vm.IsDirty);
        Assert.False(title.IsEmptyPlaceholder); // no more dashed outline / prompt
        Assert.True(title.IsPlaceholder);       // keeps its title role for export
    }

    /// <summary>Enter in a WPF TextBox inserts CRLF; the model stores one paragraph break as LF.</summary>
    [Fact]
    public void UpdateElementText_NormalizesLineBreaks()
    {
        var title = Placeholder(PlaceholderType.Title);
        _vm.UpdateElementText(title, "line 1\r\nline 2\rline 3", pushUndo: true);
        Assert.Equal("line 1\nline 2\nline 3", title.Text);
    }

    /// <summary>Setting the same text again is not a change and does not dirty the deck.</summary>
    [Fact]
    public void UpdateElementText_SameText_IsNoChange()
    {
        var title = Placeholder(PlaceholderType.Title);
        _vm.UpdateElementText(title, "Same", pushUndo: true);
        _vm.IsDirty = false;

        Assert.False(_vm.UpdateElementText(title, "Same", pushUndo: false));
        Assert.False(_vm.IsDirty);
    }

    /// <summary>Keystrokes of one edit session are one undo step (only the first pushes a snapshot).</summary>
    [Fact]
    public void UpdateElementText_OneEditSession_IsOneUndoStep()
    {
        _vm.UpdateElementText(Placeholder(PlaceholderType.Title), "H", pushUndo: true);
        _vm.UpdateElementText(Placeholder(PlaceholderType.Title), "He", pushUndo: false);
        _vm.UpdateElementText(Placeholder(PlaceholderType.Title), "Hello", pushUndo: false);

        _vm.UndoCommand.Execute(null);

        Assert.Equal("", Placeholder(PlaceholderType.Title).Text);
        Assert.True(Placeholder(PlaceholderType.Title).IsEmptyPlaceholder);
    }

    /// <summary>Images are not text: nothing changes.</summary>
    [Fact]
    public void UpdateElementText_OnImage_DoesNothing()
    {
        var image = new ElementViewModel(new ImageElement());
        Assert.False(_vm.UpdateElementText(image, "x", pushUndo: true));
    }

    // ── Shortcut isolation while editing ─────────────────────────────

    /// <summary>Editing keys stay in the text editor and never reach the window's element/slide shortcuts.</summary>
    [Theory]
    [InlineData(Key.Delete, ModifierKeys.None)]
    [InlineData(Key.Back, ModifierKeys.None)]
    [InlineData(Key.Enter, ModifierKeys.None)]
    [InlineData(Key.Left, ModifierKeys.None)]
    [InlineData(Key.Down, ModifierKeys.Shift)]
    [InlineData(Key.Home, ModifierKeys.None)]
    [InlineData(Key.End, ModifierKeys.Shift)]
    [InlineData(Key.A, ModifierKeys.Control)]
    [InlineData(Key.C, ModifierKeys.Control)]
    [InlineData(Key.V, ModifierKeys.Control)]
    [InlineData(Key.X, ModifierKeys.Control)]
    [InlineData(Key.Z, ModifierKeys.Control)]
    [InlineData(Key.Y, ModifierKeys.Control)]
    public void IsEditorOwnedKey_EditingKeys_AreOwnedByEditor(Key key, ModifierKeys modifiers) =>
        Assert.True(DraggableElement.IsEditorOwnedKey(key, modifiers));

    /// <summary>Formatting, Save and slide show shortcuts still reach the window while editing.</summary>
    [Theory]
    [InlineData(Key.B, ModifierKeys.Control)]
    [InlineData(Key.I, ModifierKeys.Control)]
    [InlineData(Key.U, ModifierKeys.Control)]
    [InlineData(Key.E, ModifierKeys.Control)]
    [InlineData(Key.S, ModifierKeys.Control)]
    [InlineData(Key.F5, ModifierKeys.None)]
    [InlineData(Key.OemPeriod, ModifierKeys.Control | ModifierKeys.Shift)]
    public void IsEditorOwnedKey_AppShortcuts_PassThrough(Key key, ModifierKeys modifiers) =>
        Assert.False(DraggableElement.IsEditorOwnedKey(key, modifiers));

    // ── Kannada round trip through save and open ─────────────────────

    /// <summary>Kannada mixed with English, typed into placeholders, survives Save and Open exactly.</summary>
    [Fact]
    public void SaveAndOpen_KannadaMixedWithEnglish_RoundTrips()
    {
        var titleText = $"{Kannada} Hello World";
        var subtitleText = $"Hello {Kannada}!\nಎರಡನೇ ಸಾಲು, second line ೧೨೩";
        _vm.UpdateElementText(Placeholder(PlaceholderType.Title), titleText, pushUndo: true);
        _vm.UpdateElementText(Placeholder(PlaceholderType.Subtitle), subtitleText, pushUndo: true);

        var path = Path.Combine(_tempDir, "kannada.pptx");
        _dialogs.SavePath = path;
        _vm.SaveAsCommand.Execute(null);
        Assert.Empty(_dialogs.Errors);
        Assert.False(_vm.IsDirty);

        var reopened = new MainViewModel(new PptxService(), new FakeDialogService { OpenPath = path });
        reopened.OpenCommand.Execute(null);
        var elements = reopened.CurrentSlide!.Elements;

        Assert.Equal(titleText, elements.Single(e => e.PlaceholderType == PlaceholderType.Title).Text);
        Assert.Equal(subtitleText, elements.Single(e => e.PlaceholderType == PlaceholderType.Subtitle).Text);
    }

    // ── Per-script runs and language tags ────────────────────────────

    /// <summary>The segmenter splits at script changes; neutral characters stay with the current script.</summary>
    [Fact]
    public void ScriptSegmenter_SplitsEnglishKannadaEnglish()
    {
        var segments = ScriptSegmenter.Split($"Hello {Kannada} and back");

        Assert.Equal(new[]
        {
            new ScriptSegment("Hello ", false),
            new ScriptSegment(Kannada + " ", true),
            new ScriptSegment("and back", false)
        }, segments);
    }

    /// <summary>
    /// Each script gets its own run: Kannada runs are kn-IN with Nirmala UI as the
    /// complex-script font, English runs are en-US without one; all keep the Latin font.
    /// </summary>
    [Fact]
    public void Export_MixedRuns_GetLanguageTagPerScript()
    {
        var model = new PresentationModel();
        var slide = new SlideModel();
        slide.Elements.Add(new TextElement
        {
            Text = $"Hello {Kannada} and back", FontFamily = "Calibri", Bold = true, X = 10, Y = 10, Width = 600, Height = 80
        });
        model.Slides.Add(slide);
        var path = Path.Combine(_tempDir, "runs.pptx");
        new PptxExportService().Save(model, path);

        using var doc = PresentationDocument.Open(path, false);
        var runs = doc.PresentationPart!.SlideParts.Single().Slide!.Descendants<D.Run>().ToList();

        Assert.Equal(new[] { "Hello ", Kannada + " ", "and back" }, runs.Select(r => r.Text!.Text));
        Assert.Equal(new[] { "en-US", "kn-IN", "en-US" }, runs.Select(r => r.RunProperties!.Language!.Value));
        Assert.Equal(new[] { null, "Nirmala UI", null },
            runs.Select(r => r.RunProperties!.GetFirstChild<D.ComplexScriptFont>()?.Typeface?.Value));
        Assert.All(runs, r => Assert.Equal("Calibri", r.RunProperties!.GetFirstChild<D.LatinFont>()!.Typeface!.Value));
        Assert.All(runs, r => Assert.True(r.RunProperties!.Bold!.Value));
        Assert.Empty(new OpenXmlValidator().Validate(doc));

        // Reading the split runs back joins them into the original text.
        var (opened, _) = new PptxImportService().Open(path);
        Assert.Equal($"Hello {Kannada} and back", ((TextElement)opened.Slides[0].Elements[0]).Text);
    }

    // ── Fonts ────────────────────────────────────────────────────────

    /// <summary>Fonts.xaml (merged into App.xaml) resolves both font resources to the SlideFonts chains.</summary>
    [Fact]
    public void FontResources_Resolve()
    {
        var dict = new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/slidecraft;component/Resources/Fonts.xaml")
        };

        var slide = Assert.IsType<FontFamily>(dict[SlideFonts.SlideResourceKey]);
        var ui = Assert.IsType<FontFamily>(dict[SlideFonts.UiResourceKey]);
        Assert.Same(SlideFonts.SlideFamily, slide);
        Assert.Same(SlideFonts.UiFamily, ui);
        Assert.Equal("Calibri, Nirmala UI, ./Assets/Fonts/#Noto Sans Kannada", slide.Source);
        Assert.StartsWith("Segoe UI Variable Text, Segoe UI, Nirmala UI, ", ui.Source);
    }

    /// <summary>The bundled Noto Sans Kannada loads from the assembly resources and has Kannada glyphs.</summary>
    [Fact]
    public void BundledKannadaFont_LoadsFromResources()
    {
        var family = new FontFamily(SlideFonts.BaseUri, SlideFonts.BundledKannadaFont);
        var typeface = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        Assert.True(typeface.TryGetGlyphTypeface(out var glyphs));
        Assert.Contains("notosanskannada-regular.ttf", glyphs.FontUri.ToString(), StringComparison.OrdinalIgnoreCase); // WPF lower-cases resource paths
        Assert.True(glyphs.CharacterToGlyphMap.ContainsKey('ನ'));
    }

    /// <summary>"Calibri Light" is drawn as Calibri at Light weight, so Bold can apply (WPF pins the Light face otherwise).</summary>
    [Fact]
    public void Resolve_FaceNamedFont_UsesRealFamilyAndWeight()
    {
        var (light, lightWeight) = SlideFonts.Resolve("Calibri Light", bold: false);
        var (_, boldWeight) = SlideFonts.Resolve("Calibri Light", bold: true);

        Assert.StartsWith("Calibri, Nirmala UI, ", light.Source);
        Assert.Equal(FontWeights.Light, lightWeight);
        Assert.Equal(FontWeights.Bold, boldWeight);
    }

    /// <summary>Ordinary and unknown fonts are kept as they are, with the Kannada fallbacks appended.</summary>
    [Theory]
    [InlineData("Calibri", "Calibri")]
    [InlineData("Not A Real Font Light", "Not A Real Font Light")]
    [InlineData("", "Calibri")]
    public void Resolve_KeepsFontAndAppendsKannadaFallback(string font, string expectedFirst)
    {
        var (family, weight) = SlideFonts.Resolve(font, bold: false);
        Assert.Equal($"{expectedFirst}, {SlideFonts.KannadaFallback}", family.Source);
        Assert.Equal(FontWeights.Normal, weight);
    }
}
