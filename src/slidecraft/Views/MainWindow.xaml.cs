using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Fluent;
using slidecraft.Controls;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// Code-behind for the main ribbon window. Handles pure UI concerns only:
/// building the editable canvas, mouse selection, fitting the zoom to the
/// window, playing a transition preview, showing or hiding the notes row,
/// keyboard handling for the title-bar search, and the close prompt.
/// All document changes go through <see cref="MainViewModel"/>.
/// </summary>
public partial class MainWindow : RibbonWindow
{
    /// <summary>Space kept around the slide when fitting it to the window (points, both sides).</summary>
    private const double FitMargin = 56;

    private readonly MainViewModel _viewModel;
    private GridLength _notesHeight = new(90);

    /// <summary>Creates the window for <paramref name="viewModel"/>.</summary>
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.CanvasRefreshRequested += RenderCanvas;
        viewModel.SlideshowRequested += OnSlideshowRequested;
        viewModel.TransitionPreviewRequested += t => TransitionAnimator.Play(SlideCanvas, t);

        RenderCanvas();
        ApplyNotesVisibility();
    }

    // ── ViewModel changes ────────────────────────────────────────────

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.CurrentSlide):
                TransitionAnimator.Reset(SlideCanvas);
                RenderCanvas();
                break;
            case nameof(MainViewModel.IsNotesPaneVisible):
                ApplyNotesVisibility();
                break;
            case nameof(MainViewModel.IsFitToWindow):
                FitZoomToWindow();
                break;
        }
    }

    // ── Canvas rendering and selection ───────────────────────────────

    /// <summary>Re-create the editable visuals for the current slide.</summary>
    private void RenderCanvas()
    {
        SlideCanvas.Children.Clear();
        var slide = _viewModel.CurrentSlide;
        if (slide == null) return;

        foreach (var element in slide.Elements)
        {
            var draggable = new DraggableElement(element);
            draggable.Selected += OnElementSelected;
            draggable.DeleteRequested += _ => _viewModel.DeleteElementCommand.Execute(null);
            draggable.Modified += () => _viewModel.IsDirty = true;
            SlideCanvas.Children.Add(draggable);
        }
    }

    /// <summary>Click selects the element; Ctrl+click adds it to (or removes it from) the selection.</summary>
    private void OnElementSelected(DraggableElement element) =>
        _viewModel.SelectElement(element.ViewModel, add: Keyboard.Modifiers.HasFlag(ModifierKeys.Control));

    /// <summary>A click on empty canvas clears the selection.</summary>
    private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource != SlideCanvas) return;
        _viewModel.SelectedElement = null;
        SlideCanvas.Focus();
    }

    // ── Zoom ─────────────────────────────────────────────────────────

    private void OnCanvasAreaSizeChanged(object sender, SizeChangedEventArgs e) => FitZoomToWindow();

    /// <summary>While Fit to Window is on, tell the view model the zoom that makes the slide fit.</summary>
    private void FitZoomToWindow()
    {
        if (!_viewModel.IsFitToWindow || CanvasScroller.ActualWidth <= 0) return;
        var scale = Math.Min((CanvasScroller.ActualWidth - FitMargin) / SlideFrame.Width,
                             (CanvasScroller.ActualHeight - FitMargin) / SlideFrame.Height);
        _viewModel.UpdateFitZoom((int)Math.Floor(Math.Max(scale, 0) * 100));
    }

    // ── Notes pane ───────────────────────────────────────────────────

    /// <summary>Collapse or restore the notes row, remembering the height the user dragged it to.</summary>
    private void ApplyNotesVisibility()
    {
        if (_viewModel.IsNotesPaneVisible)
        {
            NotesRow.Height = _notesHeight;
            NotesSplitter.Visibility = Visibility.Visible;
            NotesBox.Visibility = Visibility.Visible;
        }
        else
        {
            if (NotesRow.Height.Value > 0) _notesHeight = NotesRow.Height;
            NotesRow.Height = new GridLength(0);
            NotesSplitter.Visibility = Visibility.Collapsed;
            NotesBox.Visibility = Visibility.Collapsed;
        }
    }

    // ── Slide sorter ─────────────────────────────────────────────────

    /// <summary>Double-clicking a slide in the sorter opens it in Normal view.</summary>
    private void OnSorterDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: SlideViewModel })
            _viewModel.SetViewCommand.Execute(EditorView.Normal);
    }

    // ── Title-bar search ─────────────────────────────────────────────

    /// <summary>Alt+Q jumps to the title-bar search, as in PowerPoint.</summary>
    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.System && e.SystemKey == Key.Q && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            SearchBox.Focus();
            e.Handled = true;
        }
    }

    /// <summary>Up/Down move through results, Enter runs, Escape clears.</summary>
    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        var palette = _viewModel.Palette;
        var index = palette.SelectedResult is { } sel ? palette.Results.IndexOf(sel) : -1;
        switch (e.Key)
        {
            case Key.Down when palette.Results.Count > 0:
                palette.SelectedResult = palette.Results[Math.Min(index + 1, palette.Results.Count - 1)];
                break;
            case Key.Up when palette.Results.Count > 0:
                palette.SelectedResult = palette.Results[Math.Max(index - 1, 0)];
                break;
            case Key.Enter:
                palette.RunCommand.Execute(null);
                SlideCanvas.Focus();
                break;
            case Key.Escape:
                palette.ClearCommand.Execute(null);
                SlideCanvas.Focus();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    /// <summary>Clicking a result runs it.</summary>
    private void OnPaletteItemClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: PaletteEntry entry })
        {
            _viewModel.Palette.RunCommand.Execute(entry);
            SlideCanvas.Focus();
        }
    }

    /// <summary>Leaving the search box closes the results.</summary>
    private void OnSearchLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        _viewModel.Palette.ClearCommand.Execute(null);

    // ── Slideshow and closing ────────────────────────────────────────

    /// <summary>Open the full-screen slideshow at <paramref name="startIndex"/>.</summary>
    private void OnSlideshowRequested(int startIndex)
    {
        var window = new SlideshowWindow(_viewModel.Slides, startIndex) { Owner = this };
        window.ShowDialog();
    }

    /// <summary>Let the view model prompt to save unsaved changes; stay open if the user cancels.</summary>
    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_viewModel.ConfirmClose()) e.Cancel = true;
    }
}
