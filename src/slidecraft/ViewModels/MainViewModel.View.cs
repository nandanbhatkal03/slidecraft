using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Models;

namespace slidecraft.ViewModels;

/// <summary>How the main area shows the presentation.</summary>
public enum EditorView
{
    /// <summary>Thumbnails, one editable slide and the notes pane.</summary>
    Normal,

    /// <summary>A grid of all slides for reordering.</summary>
    SlideSorter
}

/// <summary>
/// View tab, zoom, gridlines, transitions preview, Find/Replace and Help
/// commands of <see cref="MainViewModel"/>.
/// </summary>
public partial class MainViewModel
{
    /// <summary>Smallest zoom in percent.</summary>
    public const int MinZoom = 10;

    /// <summary>Largest zoom in percent.</summary>
    public const int MaxZoom = 400;

    // ── Presentation views ───────────────────────────────────────────

    /// <summary>Normal or Slide Sorter.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNormalView), nameof(IsSlideSorterView))]
    private EditorView _viewMode = EditorView.Normal;

    /// <summary>Whether the Normal view is shown.</summary>
    public bool IsNormalView => ViewMode == EditorView.Normal;

    /// <summary>Whether the Slide Sorter view is shown.</summary>
    public bool IsSlideSorterView => ViewMode == EditorView.SlideSorter;

    /// <summary>Switch between Normal and Slide Sorter.</summary>
    [RelayCommand]
    private void SetView(EditorView view) => ViewMode = view;

    // ── Show: gridlines ──────────────────────────────────────────────

    /// <summary>Whether gridlines are drawn over the slide while editing.</summary>
    [ObservableProperty] private bool _isGridVisible;

    /// <summary>Show or hide gridlines.</summary>
    [RelayCommand]
    private void ToggleGridlines() => IsGridVisible = !IsGridVisible;

    // ── Zoom ─────────────────────────────────────────────────────────

    private int _zoomPercent = 100;

    /// <summary>Whether the slide is scaled to fit the window (the zoom follows the window size).</summary>
    [ObservableProperty] private bool _isFitToWindow = true;

    /// <summary>
    /// Zoom of the slide canvas in percent (10–400). Setting it from the UI
    /// (slider, dialog) turns off Fit to Window.
    /// </summary>
    public int ZoomPercent
    {
        get => _zoomPercent;
        set
        {
            IsFitToWindow = false;
            SetZoomValue(value);
        }
    }

    /// <summary>The zoom as a scale factor (1.0 = 100 %), for the canvas transform.</summary>
    public double ZoomScale => _zoomPercent / 100.0;

    /// <summary>Called by the view while Fit to Window is on, with the zoom that makes the slide fit.</summary>
    public void UpdateFitZoom(int percent)
    {
        if (IsFitToWindow) SetZoomValue(percent);
    }

    private void SetZoomValue(int value)
    {
        value = Math.Clamp(value, MinZoom, MaxZoom);
        if (SetProperty(ref _zoomPercent, value, nameof(ZoomPercent)))
            OnPropertyChanged(nameof(ZoomScale));
    }

    /// <summary>Fit to Window: scale the slide to the available space.</summary>
    [RelayCommand]
    private void FitToWindow() => IsFitToWindow = true;

    /// <summary>Zoom in by 10 %.</summary>
    [RelayCommand]
    private void ZoomIn() => ZoomPercent = (_zoomPercent / 10 + 1) * 10;

    /// <summary>Zoom out by 10 %.</summary>
    [RelayCommand]
    private void ZoomOut() => ZoomPercent = (int)Math.Ceiling(_zoomPercent / 10.0 - 1) * 10;

    /// <summary>View &gt; Zoom: ask for a percentage.</summary>
    [RelayCommand]
    private void ShowZoomDialog()
    {
        if (_dialogService.ShowZoomDialog(_zoomPercent) is { } percent)
            ZoomPercent = percent;
    }

    // ── Transitions ──────────────────────────────────────────────────

    /// <summary>Raised by Preview to play the current slide's transition on the canvas.</summary>
    public event Action<TransitionType>? TransitionPreviewRequested;

    /// <summary>Transitions &gt; Preview.</summary>
    [RelayCommand]
    private void PreviewTransition()
    {
        if (CurrentSlide is not null) TransitionPreviewRequested?.Invoke(CurrentSlide.Transition);
    }

    /// <summary>Transitions &gt; Apply To All: give every slide the current slide's transition.</summary>
    [RelayCommand]
    private void ApplyTransitionToAll()
    {
        if (CurrentSlide is null) return;
        var transition = CurrentSlide.Transition;
        if (Slides.All(s => s.Transition == transition)) return;
        PushUndoSnapshot();
        foreach (var s in Slides) s.Transition = transition;
        IsDirty = true;
    }

    // ── Design: slide size ───────────────────────────────────────────

    /// <summary>The only slide size this version supports.</summary>
    public bool IsWidescreen => true;

    /// <summary>Design &gt; Slide Size &gt; Widescreen (16:9): the current (and only) size; confirms the choice.</summary>
    [RelayCommand]
    private void SetWidescreen() => OnPropertyChanged(nameof(IsWidescreen));

    // ── Editing: Find / Replace ──────────────────────────────────────

    private FindReplaceViewModel? _findReplace;

    /// <summary>State of the Find / Replace dialog.</summary>
    public FindReplaceViewModel FindReplace => _findReplace ??= new FindReplaceViewModel(this);

    /// <summary>Home &gt; Find (Ctrl+F).</summary>
    [RelayCommand]
    private void ShowFind() => _dialogService.ShowFindReplace(FindReplace, replaceMode: false);

    /// <summary>Home &gt; Replace (Ctrl+H).</summary>
    [RelayCommand]
    private void ShowReplace() => _dialogService.ShowFindReplace(FindReplace, replaceMode: true);

    // ── Help ─────────────────────────────────────────────────────────

    /// <summary>Help &gt; Keyboard Shortcuts.</summary>
    [RelayCommand]
    private void ShowKeyboardShortcuts() => _dialogService.ShowKeyboardShortcuts();

    /// <summary>Help &gt; About.</summary>
    [RelayCommand]
    private void ShowAbout() => _dialogService.ShowAbout();
}
