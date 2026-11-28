using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Fluent;
using slidecraft.Controls;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// Code-behind for the main ribbon window. Handles pure UI concerns only:
/// drawing the editable canvas, element selection, showing or hiding the
/// notes row, keyboard handling for the title-bar search, and the save
/// prompt on close. All document changes go through <see cref="MainViewModel"/>.
/// </summary>
public partial class MainWindow : RibbonWindow
{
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

        RenderCanvas();
        ApplyNotesVisibility();
    }

    // ── ViewModel changes ────────────────────────────────────────────

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.CurrentSlide):
                RenderCanvas();
                break;
            case nameof(MainViewModel.IsNotesPaneVisible):
                ApplyNotesVisibility();
                break;
        }
    }

    // ── Canvas rendering ─────────────────────────────────────────────

    /// <summary>Re-create the editable visuals for the current slide, keeping the selection.</summary>
    private void RenderCanvas()
    {
        SlideCanvas.Children.Clear();
        var slide = _viewModel.CurrentSlide;
        if (slide == null) return;

        DraggableElement? toSelect = null;
        foreach (var element in slide.Elements)
        {
            var draggable = new DraggableElement(element);
            draggable.Selected += OnElementSelected;
            draggable.DeleteRequested += OnElementDeleteRequested;
            draggable.Modified += () => _viewModel.IsDirty = true;
            SlideCanvas.Children.Add(draggable);
            if (element == _viewModel.SelectedElement) toSelect = draggable;
        }

        if (toSelect != null) toSelect.IsSelected = true;
    }

    /// <summary>Select the clicked element and deselect the rest.</summary>
    private void OnElementSelected(DraggableElement element)
    {
        foreach (var child in SlideCanvas.Children)
        {
            if (child is DraggableElement de && de != element)
                de.IsSelected = false;
        }
        element.IsSelected = true;
        _viewModel.SelectedElement = element.ViewModel;
    }

    /// <summary>Delete key on a selected element.</summary>
    private void OnElementDeleteRequested(DraggableElement element)
    {
        _viewModel.SelectedElement = element.ViewModel;
        _viewModel.DeleteElementCommand.Execute(null);
    }

    /// <summary>A click on empty canvas clears the selection.</summary>
    private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource != SlideCanvas) return;
        foreach (var child in SlideCanvas.Children)
        {
            if (child is DraggableElement de) de.IsSelected = false;
        }
        _viewModel.SelectedElement = null;
        SlideCanvas.Focus();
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
