using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using slidecraft.Models;
using slidecraft.Services;
using slidecraft.ViewModels;
using Xunit;

namespace slidecraft.Tests;

/// <summary>
/// Tests for the commands behind the ribbon: clipboard, selection, font and
/// paragraph formatting, arrange, find/replace, layouts, transitions, view
/// and help.
/// </summary>
public sealed class RibbonCommandTests
{
    private readonly FakeDialogService _dialogs = new();
    private readonly InMemoryClipboardService _clipboard = new();
    private readonly MainViewModel _vm;

    /// <summary>A fresh view model on a blank slide with an in-memory clipboard.</summary>
    public RibbonCommandTests()
    {
        _vm = new MainViewModel(new PptxService(), _dialogs, clipboard: _clipboard);
        _vm.ApplyLayoutCommand.Execute(LayoutFactory.Blank); // new decks start with a Title Slide
    }

    private ElementViewModel AddText(string text)
    {
        _vm.AddTextBoxCommand.Execute(null);
        var e = _vm.SelectedElement!;
        e.Text = text;
        return e;
    }

    // ── Clipboard ────────────────────────────────────────────────────

    /// <summary>Copy then Paste duplicates the element, offset so it does not hide the original.</summary>
    [Fact]
    public void CopyPaste_SameSlide_DuplicatesWithOffset()
    {
        var original = AddText("Hello");

        _vm.CopyCommand.Execute(null);
        _vm.PasteCommand.Execute(null);

        var elements = _vm.CurrentSlide!.Elements;
        Assert.Equal(2, elements.Count);
        Assert.Equal("Hello", elements[1].Text);
        Assert.Equal(original.X + MainViewModel.PasteOffset, elements[1].X);
        Assert.Same(elements[1], _vm.SelectedElement);
    }

    /// <summary>Cut removes the element; Paste on another slide puts it there at the same position.</summary>
    [Fact]
    public void CutPaste_AcrossSlides_MovesElement()
    {
        var original = AddText("Move me");
        var (x, y) = (original.X, original.Y);

        _vm.CutCommand.Execute(null);
        Assert.Empty(_vm.CurrentSlide!.Elements);

        _vm.AddSlideCommand.Execute(null);
        _vm.PasteCommand.Execute(null);

        var pasted = Assert.Single(_vm.CurrentSlide!.Elements);
        Assert.Equal("Move me", pasted.Text);
        Assert.Equal((x, y), (pasted.X, pasted.Y));
    }

    /// <summary>A picture copied in another app pastes as an image element.</summary>
    [Fact]
    public void Paste_ExternalImage_AddsPicture()
    {
        _clipboard.SetExternalImage(CreatePng(800, 400));

        _vm.PasteCommand.Execute(null);

        var img = Assert.IsType<ImageElement>(Assert.Single(_vm.CurrentSlide!.Model.Elements));
        Assert.Equal(400, img.Width, 1);   // fitted into 400 × 300, aspect kept
        Assert.Equal(200, img.Height, 1);
    }

    /// <summary>Text copied in another app pastes as a new text box.</summary>
    [Fact]
    public void Paste_ExternalText_AddsTextBox()
    {
        _clipboard.SetExternalText("From Notepad");

        _vm.PasteCommand.Execute(null);

        Assert.Equal("From Notepad", Assert.Single(_vm.CurrentSlide!.Elements).Text);
    }

    // ── Selection ────────────────────────────────────────────────────

    /// <summary>Select All selects every element; Delete then removes all of them in one undo step.</summary>
    [Fact]
    public void SelectAll_ThenDelete_RemovesAll_UndoRestores()
    {
        AddText("a");
        AddText("b");
        AddText("c");

        _vm.SelectAllCommand.Execute(null);
        Assert.Equal(3, _vm.SelectedElements.Count);

        _vm.DeleteElementCommand.Execute(null);
        Assert.Empty(_vm.CurrentSlide!.Elements);

        _vm.UndoCommand.Execute(null);
        Assert.Equal(3, _vm.CurrentSlide!.Elements.Count);
    }

    /// <summary>Selecting one element clears the others.</summary>
    [Fact]
    public void SelectingElement_ClearsOtherSelection()
    {
        var a = AddText("a");
        var b = AddText("b");

        _vm.SelectedElement = a;

        Assert.True(a.IsSelected);
        Assert.False(b.IsSelected);
    }

    // ── Font ─────────────────────────────────────────────────────────

    /// <summary>Bold, italic, underline and strikethrough toggle on and off.</summary>
    [Fact]
    public void FontToggles_TurnOnAndOff()
    {
        var e = AddText("x");

        _vm.ToggleBoldCommand.Execute(null);
        _vm.ToggleItalicCommand.Execute(null);
        _vm.ToggleUnderlineCommand.Execute(null);
        _vm.ToggleStrikethroughCommand.Execute(null);
        Assert.True(e.Bold && e.Italic && e.Underline && e.Strikethrough);

        _vm.ToggleUnderlineCommand.Execute(null);
        Assert.False(e.Underline);
    }

    /// <summary>Formatting applies to every selected text box at once.</summary>
    [Fact]
    public void Format_AppliesToAllSelected()
    {
        var a = AddText("a");
        var b = AddText("b");
        _vm.SelectAllCommand.Execute(null);

        _vm.ToggleBoldCommand.Execute(null);
        _vm.SetColorCommand.Execute("1F4E79");

        Assert.True(a.Bold && b.Bold);
        Assert.Equal("1F4E79", a.ColorHex);
        Assert.Equal("1F4E79", b.ColorHex);
    }

    /// <summary>Increase / Decrease Font Size step through the PowerPoint size list.</summary>
    [Fact]
    public void IncreaseDecreaseFontSize_FollowSizeList()
    {
        var e = AddText("x");
        _vm.SetFontSizeCommand.Execute(18.0);

        _vm.IncreaseFontSizeCommand.Execute(null);
        Assert.Equal(20, e.FontSize);
        _vm.DecreaseFontSizeCommand.Execute(null);
        _vm.DecreaseFontSizeCommand.Execute(null);
        Assert.Equal(16, e.FontSize);
    }

    /// <summary>The font box sets the font; the Font Colour button reapplies the last colour picked.</summary>
    [Fact]
    public void FontFamilyAndLastColour()
    {
        var a = AddText("a");
        _vm.FontFamilyText = "Georgia";
        _vm.SetColorCommand.Execute("27AE60");
        Assert.Equal("Georgia", a.FontFamily);

        var b = AddText("b");
        _vm.ApplyFontColorCommand.Execute(null);
        Assert.Equal("27AE60", b.ColorHex);
    }

    /// <summary>Clear All Formatting removes character formatting and restores the default size.</summary>
    [Fact]
    public void ClearFormatting_ResetsCharacterFormatting()
    {
        var e = AddText("x");
        _vm.ToggleBoldCommand.Execute(null);
        _vm.ToggleUnderlineCommand.Execute(null);
        _vm.SetColorCommand.Execute("FF0000");
        _vm.SetFontSizeCommand.Execute(40.0);

        _vm.ClearFormattingCommand.Execute(null);

        Assert.False(e.Bold || e.Underline);
        Assert.Equal("000000", e.ColorHex);
        Assert.Equal(MainViewModel.DefaultTextBoxFontSize, e.FontSize);
    }

    // ── Paragraph ────────────────────────────────────────────────────

    /// <summary>Alignment buttons set the alignment and report it for the ribbon toggles.</summary>
    [Fact]
    public void Alignment_SetsAndReports()
    {
        var e = AddText("x");

        _vm.SetAlignmentCommand.Execute(TextAlign.Center);

        Assert.Equal(TextAlign.Center, e.Alignment);
        Assert.True(_vm.IsAlignCenter);
        Assert.False(_vm.IsAlignLeft);
    }

    // ── Arrange ──────────────────────────────────────────────────────

    /// <summary>Bring to Front / Send to Back / Forward / Backward change the z-order in model and view model.</summary>
    [Fact]
    public void Arrange_ChangesZOrder()
    {
        var a = AddText("a");
        var b = AddText("b");
        var c = AddText("c");
        var order = () => string.Concat(_vm.CurrentSlide!.Elements.Select(e => e.Text));

        _vm.SelectedElement = a;
        _vm.BringToFrontCommand.Execute(null);
        Assert.Equal("bca", order());

        _vm.SendBackwardCommand.Execute(null);
        Assert.Equal("bac", order());

        _vm.SelectedElement = c;
        _vm.SendToBackCommand.Execute(null);
        Assert.Equal("cba", order());

        _vm.BringForwardCommand.Execute(null);
        Assert.Equal("bca", order());
        Assert.Equal("bca", string.Concat(_vm.CurrentSlide!.Model.Elements.OfType<TextElement>().Select(t => t.Text)));
    }

    // ── Find / Replace ───────────────────────────────────────────────

    /// <summary>Find Next goes to the slide containing the text and selects that box.</summary>
    [Fact]
    public void FindNext_SelectsMatchOnLaterSlide()
    {
        AddText("Alpha");
        _vm.AddSlideCommand.Execute(null);
        var target = AddText("Beta gamma");
        _vm.CurrentSlide = _vm.Slides[0];

        _vm.FindReplace.FindText = "GAMMA";
        _vm.FindReplace.FindNextCommand.Execute(null);

        Assert.Same(_vm.Slides[1], _vm.CurrentSlide);
        Assert.Same(target, _vm.SelectedElement);
    }

    /// <summary>Match Case excludes differently-cased text; no match reports "not found".</summary>
    [Fact]
    public void FindNext_MatchCase_NoMatch_ReportsNotFound()
    {
        AddText("Hello");

        _vm.FindReplace.FindText = "hello";
        _vm.FindReplace.MatchCase = true;
        _vm.FindReplace.FindNextCommand.Execute(null);

        Assert.Equal("Find_NotFound", _vm.FindReplace.StatusText);
    }

    /// <summary>Replace All changes every occurrence on every slide as one undo step.</summary>
    [Fact]
    public void ReplaceAll_AcrossSlides_SingleUndo()
    {
        AddText("cat and cat");
        _vm.AddSlideCommand.Execute(null);
        AddText("Cat");

        _vm.FindReplace.FindText = "cat";
        _vm.FindReplace.ReplaceText = "dog";
        _vm.FindReplace.ReplaceAllCommand.Execute(null);

        Assert.Equal("dog and dog", _vm.Slides[0].Elements[0].Text);
        Assert.Equal("dog", _vm.Slides[1].Elements[0].Text);

        _vm.UndoCommand.Execute(null);
        Assert.Equal("cat and cat", _vm.Slides[0].Elements[0].Text);
        Assert.Equal("Cat", _vm.Slides[1].Elements[0].Text);
    }

    /// <summary>Replace changes the current match and moves to the next.</summary>
    [Fact]
    public void Replace_ReplacesCurrentThenAdvances()
    {
        var e = AddText("one one");
        _vm.FindReplace.FindText = "one";
        _vm.FindReplace.ReplaceText = "two";

        _vm.FindReplace.FindNextCommand.Execute(null);
        _vm.FindReplace.ReplaceCommand.Execute(null);
        Assert.Equal("two one", e.Text);

        _vm.FindReplace.ReplaceCommand.Execute(null);
        Assert.Equal("two two", e.Text);
    }

    /// <summary>Find and Replace open the dialog in the right mode.</summary>
    [Fact]
    public void FindAndReplace_OpenDialog()
    {
        _vm.ShowFindCommand.Execute(null);
        _vm.ShowReplaceCommand.Execute(null);
        Assert.Equal(new[] { false, true }, _dialogs.FindReplaceRequests);
    }

    // ── Slides and layouts ───────────────────────────────────────────

    /// <summary>Reset moves layout placeholders back and re-adds a deleted one.</summary>
    [Fact]
    public void ResetLayout_RestoresPlaceholders()
    {
        _vm.AddSlideCommand.Execute(LayoutFactory.TitleContent);
        var title = _vm.CurrentSlide!.Elements.Single(e => e.PlaceholderType == PlaceholderType.Title);
        title.X = 300;
        title.FontSize = 12;
        _vm.SelectedElement = _vm.CurrentSlide.Elements.Single(e => e.PlaceholderType == PlaceholderType.Body);
        _vm.DeleteElementCommand.Execute(null);

        _vm.ResetLayoutCommand.Execute(null);

        var template = LayoutFactory.TemplateFor(LayoutFactory.TitleContent, PlaceholderType.Title)!;
        Assert.Equal(template.X, title.X);
        Assert.Equal(template.FontSize, title.FontSize);
        Assert.Contains(_vm.CurrentSlide.Elements, e => e.PlaceholderType == PlaceholderType.Body);
    }

    /// <summary>Moving a slide reorders model and view model and keeps it selected.</summary>
    [Fact]
    public void MoveSlide_Reorders()
    {
        _vm.AddSlideCommand.Execute(null);
        _vm.AddSlideCommand.Execute(null);
        var first = _vm.Slides[0];

        _vm.MoveSlide(0, 2);

        Assert.Same(first, _vm.Slides[2]);
        Assert.Same(first.Model, _vm.Presentation.Slides[2]);
        Assert.Equal(new[] { 1, 2, 3 }, _vm.Slides.Select(s => s.SlideNumber));
        Assert.Same(first, _vm.CurrentSlide);
    }

    // ── Transitions ──────────────────────────────────────────────────

    /// <summary>Apply To All copies the current transition to every slide; Preview requests the animation.</summary>
    [Fact]
    public void Transitions_ApplyToAllAndPreview()
    {
        _vm.AddSlideCommand.Execute(null);
        _vm.AddSlideCommand.Execute(null);
        _vm.SetTransitionCommand.Execute(TransitionType.Wipe);
        var previews = new List<TransitionType>();
        _vm.TransitionPreviewRequested += previews.Add;

        _vm.ApplyTransitionToAllCommand.Execute(null);
        _vm.PreviewTransitionCommand.Execute(null);

        Assert.All(_vm.Presentation.Slides, s => Assert.Equal(TransitionType.Wipe, s.Transition));
        Assert.Equal(new[] { TransitionType.Wipe }, previews);
        Assert.Equal(TransitionType.Wipe, _vm.CurrentTransition!.Value);
    }

    // ── View ─────────────────────────────────────────────────────────

    /// <summary>Zoom is clamped to 10–400 %, turns off Fit to Window, and Fit to Window turns it back on.</summary>
    [Fact]
    public void Zoom_ClampsAndFitToWindow()
    {
        Assert.True(_vm.IsFitToWindow);

        _vm.ZoomPercent = 1000;
        Assert.Equal(MainViewModel.MaxZoom, _vm.ZoomPercent);
        Assert.False(_vm.IsFitToWindow);

        _dialogs.ZoomAnswer = 66;
        _vm.ShowZoomDialogCommand.Execute(null);
        Assert.Equal(66, _vm.ZoomPercent);

        _vm.FitToWindowCommand.Execute(null);
        _vm.UpdateFitZoom(5);
        Assert.True(_vm.IsFitToWindow);
        Assert.Equal(MainViewModel.MinZoom, _vm.ZoomPercent);
    }

    /// <summary>The status bar's − / + buttons step the zoom by 10 % within 10–400 %.</summary>
    [Fact]
    public void ZoomInOut_StepByTen_WithinLimits()
    {
        _vm.ZoomPercent = 100;

        _vm.ZoomInCommand.Execute(null);
        Assert.Equal(110, _vm.ZoomPercent);
        _vm.ZoomOutCommand.Execute(null);
        _vm.ZoomOutCommand.Execute(null);
        Assert.Equal(90, _vm.ZoomPercent);

        _vm.ZoomPercent = 15;
        _vm.ZoomOutCommand.Execute(null);
        Assert.Equal(MainViewModel.MinZoom, _vm.ZoomPercent);
        _vm.ZoomPercent = 395;
        _vm.ZoomInCommand.Execute(null);
        Assert.Equal(MainViewModel.MaxZoom, _vm.ZoomPercent);
        Assert.Equal(4.0, _vm.ZoomScale);
    }

    /// <summary>Normal / Slide Sorter switch, gridlines toggle, and the Help dialogs open.</summary>
    [Fact]
    public void ViewModesGridlinesAndHelp()
    {
        _vm.SetViewCommand.Execute(EditorView.SlideSorter);
        Assert.True(_vm.IsSlideSorterView);
        _vm.SetViewCommand.Execute(EditorView.Normal);
        Assert.True(_vm.IsNormalView);

        _vm.ToggleGridlinesCommand.Execute(null);
        Assert.True(_vm.IsGridVisible);

        _vm.ShowKeyboardShortcutsCommand.Execute(null);
        _vm.ShowAboutCommand.Execute(null);
        Assert.Equal(new[] { "Shortcuts", "About" }, _dialogs.InfoDialogs);
    }

    /// <summary>Every shortcut and library description in Help refers to an existing string key.</summary>
    [Fact]
    public void HelpContent_UsesExistingKeys()
    {
        var keys = LocalizationTests.LoadKeys("en");
        Assert.All(HelpContent.Shortcuts, s => Assert.Contains(s.DescriptionKey, keys));
        Assert.All(HelpContent.Libraries, l => Assert.Contains(l.PurposeKey, keys));
    }

    private static byte[] CreatePng(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }
}
