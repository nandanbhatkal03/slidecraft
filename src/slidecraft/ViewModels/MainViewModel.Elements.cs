using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Models;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// Selection, clipboard (Cut / Copy / Paste), delete, z-order (Arrange),
/// layout reset and slide reordering commands of <see cref="MainViewModel"/>.
/// </summary>
public partial class MainViewModel
{
    /// <summary>Distance in points that pasted elements are shifted when they would land on top of an existing one.</summary>
    public const double PasteOffset = 12;

    /// <summary>Largest size an inserted or pasted picture gets initially (points), keeping its aspect ratio.</summary>
    private const double MaxImageWidth = 400, MaxImageHeight = 300;

    // ── Selection ────────────────────────────────────────────────────

    /// <summary>All selected elements on the current slide (in z-order).</summary>
    public IReadOnlyList<ElementViewModel> SelectedElements =>
        CurrentSlide?.Elements.Where(e => e.IsSelected).ToList() ?? new List<ElementViewModel>();

    /// <summary>Whether anything is selected (enables Cut, Copy, Delete, Arrange).</summary>
    public bool HasSelection => SelectedElement is not null;

    partial void OnSelectedElementChanged(ElementViewModel? oldValue, ElementViewModel? newValue)
    {
        if (newValue is null || !newValue.IsSelected)
        {
            ClearSelectionFlags();
            if (newValue is not null) newValue.IsSelected = true;
        }
        NotifyFormatState();
    }

    private void ClearSelectionFlags()
    {
        foreach (var slide in Slides)
            foreach (var e in slide.Elements.Where(e => e.IsSelected))
                e.IsSelected = false;
    }

    /// <summary>
    /// Select an element clicked on the canvas. With <paramref name="add"/>
    /// (Ctrl+click) the element is added to, or removed from, the selection.
    /// </summary>
    public void SelectElement(ElementViewModel element, bool add)
    {
        if (!add)
        {
            SelectedElement = element;
            return;
        }
        if (!element.IsSelected)
        {
            element.IsSelected = true;
            SelectedElement = element;
            return;
        }
        element.IsSelected = false;
        if (SelectedElement == element)
            SelectedElement = SelectedElements.FirstOrDefault(); // null clears everything, which is right when none remain
        NotifyFormatState();
    }

    // ── Inline text editing ──────────────────────────────────────────

    /// <summary>
    /// Write text typed in the canvas editor to <paramref name="element"/>. Called on
    /// every keystroke, so thumbnails follow the typing. Line breaks are stored as
    /// <c>\n</c> (a WPF <c>TextBox</c> inserts <c>\r\n</c> on Enter). With
    /// <paramref name="pushUndo"/> (the first change of an edit session) an undo
    /// snapshot is taken first, so one Undo reverts the whole edit.
    /// </summary>
    /// <returns>Whether the text changed.</returns>
    public bool UpdateElementText(ElementViewModel element, string text, bool pushUndo)
    {
        if (!element.IsText) return false;
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        if (element.Text == text) return false;
        if (pushUndo) PushUndoSnapshot();
        element.Text = text;
        IsDirty = true;
        return true;
    }

    /// <summary>Select every element on the current slide (Ctrl+A).</summary>
    [RelayCommand]
    private void SelectAll()
    {
        if (CurrentSlide is null || CurrentSlide.Elements.Count == 0) return;
        foreach (var e in CurrentSlide.Elements) e.IsSelected = true;
        SelectedElement = CurrentSlide.Elements[0];
        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Go to a slide and select one of its elements (used by Find).</summary>
    public void SelectSearchResult(int slideIndex, int elementIndex)
    {
        if (slideIndex < 0 || slideIndex >= Slides.Count) return;
        CurrentSlide = Slides[slideIndex];
        if (elementIndex >= 0 && elementIndex < CurrentSlide.Elements.Count)
            SelectedElement = CurrentSlide.Elements[elementIndex];
        CanvasRefreshRequested?.Invoke();
    }

    // ── Delete / Cut / Copy / Paste ──────────────────────────────────

    /// <summary>Delete the selected elements (Delete key).</summary>
    [RelayCommand]
    private void DeleteElement()
    {
        var targets = SelectedElements;
        if (CurrentSlide is null || targets.Count == 0) return;
        PushUndoSnapshot();
        foreach (var t in targets) CurrentSlide.RemoveElement(t);
        SelectedElement = null;
        MarkChanged();
    }

    /// <summary>Copy the selected elements (Ctrl+C); text and a single picture also paste into other apps.</summary>
    [RelayCommand]
    private void Copy()
    {
        var targets = SelectedElements;
        if (targets.Count == 0) return;
        var models = targets.Select(t => t.Model).ToList();
        var json = JsonSerializer.Serialize(models, _jsonOptions);
        var text = string.Join(Environment.NewLine,
            targets.Where(t => t.IsText && !t.IsEmptyPlaceholder).Select(t => t.Text));
        var png = targets.Count == 1 && targets[0].Model is ImageElement { Extension: "png" } img ? img.Data : null;
        _clipboard.SetElements(json, text, png);
    }

    /// <summary>Cut the selected elements (Ctrl+X).</summary>
    [RelayCommand]
    private void Cut()
    {
        if (SelectedElements.Count == 0) return;
        Copy();
        DeleteElement();
    }

    /// <summary>
    /// Paste (Ctrl+V): elements copied in this app (on any slide), otherwise a
    /// picture from another app, otherwise plain text as a new text box.
    /// </summary>
    [RelayCommand]
    private void Paste()
    {
        if (CurrentSlide is null) return;
        var elements = ReadClipboardElements();
        if (elements.Count == 0) return;

        PushUndoSnapshot();
        AvoidOverlap(elements);
        ElementViewModel? last = null;
        foreach (var e in elements)
        {
            last = CurrentSlide.AddElement(e);
            last.IsSelected = true;
        }
        foreach (var other in CurrentSlide.Elements.Where(x => x.IsSelected && !elements.Contains(x.Model)))
            other.IsSelected = false;
        SelectedElement = last;
        MarkChanged();
    }

    /// <summary>Turn whatever is on the clipboard into new slide elements.</summary>
    private List<SlideElement> ReadClipboardElements()
    {
        if (_clipboard.GetElementsJson() is { } json)
        {
            try
            {
                return JsonSerializer.Deserialize<List<SlideElement>>(json, _jsonOptions) ?? new List<SlideElement>();
            }
            catch (JsonException)
            {
                return new List<SlideElement>();
            }
        }
        if (_clipboard.GetImagePng() is { } png && CreateImageElement(png, "png") is { } image)
            return new List<SlideElement> { image };
        if (_clipboard.GetText() is { Length: > 0 } text)
            return new List<SlideElement> { NewTextBox(text.Replace("\r\n", "\n")) };
        return new List<SlideElement>();
    }

    /// <summary>Shift pasted elements down-right while they would sit exactly on an existing element.</summary>
    private void AvoidOverlap(List<SlideElement> pasted)
    {
        if (CurrentSlide is null) return;
        while (pasted.Any(p => CurrentSlide.Elements.Any(e => Math.Abs(e.X - p.X) < 0.5 && Math.Abs(e.Y - p.Y) < 0.5)))
        {
            foreach (var p in pasted)
            {
                p.X += PasteOffset;
                p.Y += PasteOffset;
            }
        }
    }

    /// <summary>A plain text box with the default font and size.</summary>
    private static TextElement NewTextBox(string text) => new()
    {
        X = 100, Y = 100, Width = 400, Height = 60,
        Text = text,
        FontSize = DefaultTextBoxFontSize
    };

    /// <summary>
    /// Create a picture element from encoded image bytes, sized to fit
    /// 400 × 300 pt with its aspect ratio kept, or <c>null</c> if the bytes are not a readable image.
    /// </summary>
    public static ImageElement? CreateImageElement(byte[] data, string extension)
    {
        try
        {
            var frame = BitmapDecoder.Create(new MemoryStream(data), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            double w = frame.PixelWidth, h = frame.PixelHeight;
            if (w <= 0 || h <= 0) return null;
            double scale = Math.Min(1, Math.Min(MaxImageWidth / w, MaxImageHeight / h));
            return new ImageElement
            {
                X = 100, Y = 100, Width = w * scale, Height = h * scale,
                Data = data, Extension = extension
            };
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException or ArgumentException)
        {
            return null;
        }
    }

    // ── Arrange (z-order) ────────────────────────────────────────────

    /// <summary>Bring the selected element in front of all others.</summary>
    [RelayCommand]
    private void BringToFront() => Reorder(_ => int.MaxValue);

    /// <summary>Send the selected element behind all others.</summary>
    [RelayCommand]
    private void SendToBack() => Reorder(_ => -1);

    /// <summary>Bring the selected element one step forward.</summary>
    [RelayCommand]
    private void BringForward() => Reorder(i => i + 1);

    /// <summary>Send the selected element one step backward.</summary>
    [RelayCommand]
    private void SendBackward() => Reorder(i => i - 1);

    /// <summary>Move the selected element to the index computed from its current one (clamped).</summary>
    private void Reorder(Func<int, int> target)
    {
        if (CurrentSlide is null || SelectedElement is null) return;
        var from = CurrentSlide.Elements.IndexOf(SelectedElement);
        var to = Math.Clamp(target(from), 0, CurrentSlide.Elements.Count - 1);
        if (from < 0 || from == to) return;
        PushUndoSnapshot();
        CurrentSlide.MoveElement(from, to);
        MarkChanged();
    }

    // ── Layout reset and slide order ─────────────────────────────────

    /// <summary>Reset: put the layout's placeholders back in their default position and format, re-adding any that were deleted.</summary>
    [RelayCommand]
    private void ResetLayout()
    {
        if (CurrentSlide is null) return;
        var templates = LayoutFactory.Templates(CurrentSlide.Model.Layout);
        if (templates.Count == 0) return;
        PushUndoSnapshot();
        foreach (var template in templates)
        {
            var existing = CurrentSlide.Elements.FirstOrDefault(e => e.IsText && e.PlaceholderType == template.Type);
            if (existing is null) CurrentSlide.AddElement(LayoutFactory.Create(template));
            else ApplyTemplate(existing, template);
        }
        MarkChanged();
    }

    private static void ApplyTemplate(ElementViewModel e, PlaceholderTemplate t)
    {
        e.X = t.X; e.Y = t.Y; e.Width = t.Width; e.Height = t.Height;
        e.FontSize = t.FontSize;
        e.FontFamily = t.FontFamily;
        e.Alignment = t.Alignment;
        e.VerticalAnchor = t.Anchor;
    }

    /// <summary>Drag-and-drop in the thumbnails or slide sorter: move a slide to a new position.</summary>
    [RelayCommand]
    private void MoveSlideTo(Helpers.ItemMove move) => MoveSlide(move.From, move.To);

    /// <summary>Move a slide from one position to another (one undo step).</summary>
    public void MoveSlide(int from, int to)
    {
        if (from < 0 || from >= Slides.Count || to < 0 || to >= Slides.Count || from == to) return;
        PushUndoSnapshot();
        var model = Presentation.Slides[from];
        Presentation.Slides.RemoveAt(from);
        Presentation.Slides.Insert(to, model);
        Slides.Move(from, to);
        RenumberSlides();
        CurrentSlide = Slides[to];
        IsDirty = true;
    }
}
