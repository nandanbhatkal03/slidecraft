using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using slidecraft.Services;
using slidecraft.ViewModels;

namespace slidecraft.Controls;

/// <summary>
/// An element on the editing canvas. Click selects it (Ctrl+click adds to
/// the selection), drag moves it, the 8 handles of <see cref="ResizeAdorner"/>
/// resize it, double-click edits text, and a single click on an empty
/// placeholder starts typing. Empty placeholders show a dashed outline and
/// the localized "Click to add …" prompt; they exist only in the editor.
/// </summary>
public sealed class DraggableElement : ContentControl
{
    /// <summary>The element view model this control represents.</summary>
    public ElementViewModel ViewModel { get; }

    private bool _isDragging;
    private Point _dragStart;
    private double _startX, _startY;

    private bool _isSelected;
    private ResizeAdorner? _adorner;

    // The root must have a (transparent) background: a ContentControl's default
    // template never paints Control.Background, and every child below is
    // IsHitTestVisible=false, so without this the element is invisible to the
    // mouse and clicks fall through to the canvas (see docs/TextEditingDiagnosis.md).
    private readonly Grid _root = new() { Background = Brushes.Transparent };
    private readonly Rectangle _placeholderOutline = new()
    {
        Stroke = Brushes.Gray, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 },
        IsHitTestVisible = false
    };
    private TextBlock? _textBlock;
    private TextBox? _editBox;
    private bool _isEditing;
    private bool _editHasChanges;

    /// <summary>Raised when this element is clicked.</summary>
    public event Action<DraggableElement>? Selected;

    /// <summary>Raised when the user presses Delete on a selected element.</summary>
    public event Action<DraggableElement>? DeleteRequested;

    /// <summary>Raised when the element was moved, resized or edited (marks the deck dirty).</summary>
    public event Action? Modified;

    /// <summary>Allows the adorner to raise <see cref="Modified"/>.</summary>
    public void NotifyModified() => Modified?.Invoke();

    /// <summary>The main view model (for undo snapshots), found through the window.</summary>
    public MainViewModel? GetMainViewModel() => Window.GetWindow(this)?.DataContext as MainViewModel;

    /// <summary>Whether the inline text editor is open.</summary>
    public bool IsEditing => _isEditing;

    /// <summary>Whether the element shows its selection handles; follows <see cref="ElementViewModel.IsSelected"/>.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        private set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            if (value) ShowAdorner();
            else
            {
                HideAdorner();
                EndTextEdit();
            }
        }
    }

    /// <summary>Creates the control for <paramref name="vm"/>.</summary>
    public DraggableElement(ElementViewModel vm)
    {
        ViewModel = vm;
        DataContext = vm;
        Focusable = true;
        FocusVisualStyle = null;
        // Ideal layout keeps glyph shapes and widths exact under the canvas zoom, so Kannada
        // conjuncts shape and wrap the same at every zoom; Auto picks ClearType or grayscale.
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.Auto);

        Canvas.SetLeft(this, vm.X);
        Canvas.SetTop(this, vm.Y);
        Width = vm.Width;
        Height = vm.Height;

        Content = _root;
        BuildContent();

        vm.PropertyChanged += OnViewModelPropertyChanged;
        LocalizationService.Instance.LanguageChanged += RefreshVisual;
        Loaded += (_, _) => IsSelected = ViewModel.IsSelected;
        Unloaded += (_, _) =>
        {
            ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
            LocalizationService.Instance.LanguageChanged -= RefreshVisual;
        };
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        MouseMove += OnMouseMove;
        KeyDown += OnKeyDown;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ElementViewModel.IsSelected):
                if (IsLoaded) IsSelected = ViewModel.IsSelected;
                break;
            case nameof(ElementViewModel.X): Canvas.SetLeft(this, ViewModel.X); break;
            case nameof(ElementViewModel.Y): Canvas.SetTop(this, ViewModel.Y); break;
            case nameof(ElementViewModel.Width): Width = ViewModel.Width; break;
            case nameof(ElementViewModel.Height): Height = ViewModel.Height; break;
            default: RefreshVisual(); break;
        }
    }

    // ── Content ──────────────────────────────────────────────────────

    private void BuildContent()
    {
        if (ViewModel.IsText)
        {
            _textBlock = new TextBlock { TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false };
            _root.Children.Add(_placeholderOutline);
            _root.Children.Add(_textBlock);
            RefreshVisual();
        }
        else if (ViewModel.IsImage && ViewModel.ImageSource != null)
        {
            _root.Children.Add(new Image { Source = ViewModel.ImageSource, Stretch = Stretch.Fill, IsHitTestVisible = false });
        }
    }

    /// <summary>Show the text (or the grey prompt of an empty placeholder) with the current formatting.</summary>
    public void RefreshVisual()
    {
        if (_textBlock is null) return;
        var vm = ViewModel;
        var empty = vm.IsEmptyPlaceholder;

        // While editing, the outline marks an empty placeholder's box; once text is
        // typed the placeholder looks like any other text box (no outline, no prompt).
        _placeholderOutline.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        _textBlock.Text = empty ? LocalizationService.Instance.Get(vm.PromptKey) : vm.Text;
        _textBlock.Foreground = empty ? Brushes.Gray : SlideRenderer.BrushFromHex(vm.ColorHex);
        _textBlock.FontSize = vm.FontSize;
        _textBlock.FontFamily = vm.FontFamilyValue;
        _textBlock.FontWeight = vm.FontWeightValue;
        _textBlock.FontStyle = vm.Italic ? FontStyles.Italic : FontStyles.Normal;
        _textBlock.TextDecorations = empty ? null : vm.TextDecorationsValue;
        _textBlock.TextAlignment = empty && vm.Alignment == Models.TextAlign.Left && vm.PlaceholderType != Models.PlaceholderType.Body
            ? TextAlignment.Center : vm.TextAlignmentValue;
        _textBlock.VerticalAlignment = vm.VerticalAlignmentValue;
        _textBlock.Padding = ElementViewModel.TextPadding;

        if (_editBox is not null) ApplyEditorFormatting(_editBox);
    }

    /// <summary>
    /// Give the editor the element's own formatting. Every value is set locally,
    /// so the app's light/dark theme can never change the text colour: slide text
    /// uses the element's ColorHex (default black on a white slide).
    /// </summary>
    private void ApplyEditorFormatting(TextBox box)
    {
        var vm = ViewModel;
        var brush = SlideRenderer.BrushFromHex(vm.ColorHex);
        box.FontSize = vm.FontSize;
        box.FontFamily = vm.FontFamilyValue;
        box.FontWeight = vm.FontWeightValue;
        box.FontStyle = vm.Italic ? FontStyles.Italic : FontStyles.Normal;
        box.TextDecorations = vm.TextDecorationsValue;
        box.TextAlignment = vm.TextAlignmentValue;
        box.VerticalContentAlignment = vm.VerticalAlignmentValue;
        // At least one full line (Kannada glyphs are taller than Latin), even in a very short box.
        box.MinHeight = vm.FontSize * 1.5 + ElementViewModel.TextPadding.Top + ElementViewModel.TextPadding.Bottom;
        box.Foreground = brush;
        box.CaretBrush = brush;
    }

    // ── Selection adorner ────────────────────────────────────────────

    private void ShowAdorner()
    {
        var layer = AdornerLayer.GetAdornerLayer(this);
        if (layer == null || _adorner != null) return;
        _adorner = new ResizeAdorner(this);
        layer.Add(_adorner);
    }

    private void HideAdorner()
    {
        if (_adorner == null) return;
        AdornerLayer.GetAdornerLayer(this)?.Remove(_adorner);
        _adorner = null;
    }

    // ── Mouse: select, drag, edit ────────────────────────────────────

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isEditing) return; // let the text box handle the click

        bool clickToType = ViewModel.IsEmptyPlaceholder && e.ClickCount == 1;
        if (ViewModel.IsText && (e.ClickCount == 2 || clickToType))
        {
            Selected?.Invoke(this);
            BeginTextEdit(selectAll: e.ClickCount == 2);
            e.Handled = true;
            return;
        }

        Selected?.Invoke(this);
        Focus();
        _isDragging = true;
        _dragStart = e.GetPosition(Parent as UIElement);
        _startX = Canvas.GetLeft(this);
        _startY = Canvas.GetTop(this);
        CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        ReleaseMouseCapture();

        double finalX = Canvas.GetLeft(this), finalY = Canvas.GetTop(this);
        if (Math.Abs(finalX - _startX) > 0.5 || Math.Abs(finalY - _startY) > 0.5)
        {
            GetMainViewModel()?.PushUndoSnapshot();
            ViewModel.X = finalX;
            ViewModel.Y = finalY;
            Modified?.Invoke();
        }
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        var pos = e.GetPosition(Parent as UIElement);
        var newX = Math.Clamp(_startX + pos.X - _dragStart.X, -Width / 2, SlideRenderer.SlideWidth - Width / 2);
        var newY = Math.Clamp(_startY + pos.Y - _dragStart.Y, -Height / 2, SlideRenderer.SlideHeight - Height / 2);
        Canvas.SetLeft(this, newX);
        Canvas.SetTop(this, newY);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && _isSelected && !_isEditing)
        {
            DeleteRequested?.Invoke(this);
            e.Handled = true;
        }
    }

    // ── Inline text editing ──────────────────────────────────────────

    /// <summary>
    /// Open the inline editor over the element with keyboard focus and a visible
    /// caret. <paramref name="selectAll"/> (double-click) selects the existing text;
    /// otherwise the caret goes to the end.
    /// </summary>
    public void BeginTextEdit(bool selectAll)
    {
        if (_isEditing || _textBlock is null) return;
        _isEditing = true;
        _editHasChanges = false;

        var box = new TextBox
        {
            Text = ViewModel.Text,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            AcceptsTab = true,
            IsReadOnly = false,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = ElementViewModel.TextPadding,
            FocusVisualStyle = null,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        InputMethod.SetIsInputMethodEnabled(box, true); // Windows keyboards, IME and transliteration (e.g. Kannada)
        ApplyEditorFormatting(box);
        box.TextChanged += OnEditorTextChanged;
        box.LostKeyboardFocus += OnEditorLostKeyboardFocus;
        box.KeyDown += OnEditorKeyDown;
        _editBox = box;

        _textBlock.Visibility = Visibility.Hidden;
        _root.Children.Add(box);

        // Focus after the click has finished routing and the box has been laid out;
        // a synchronous Focus() inside MouseDown can be undone by the click itself.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (_editBox != box) return;
            box.Focus();
            Keyboard.Focus(box);
            if (selectAll) box.SelectAll();
            else box.CaretIndex = box.Text.Length;
        });
    }

    /// <summary>Commit every keystroke to the model, so thumbnails and the dirty flag follow the typing.</summary>
    private void OnEditorTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        var main = GetMainViewModel();
        bool changed;
        if (main is not null)
            changed = main.UpdateElementText(ViewModel, box.Text, pushUndo: !_editHasChanges);
        else
        {
            var text = box.Text.Replace("\r\n", "\n");
            changed = ViewModel.Text != text;
            ViewModel.Text = text;
        }
        if (!changed) return;
        _editHasChanges = true;
        Modified?.Invoke();
    }

    /// <summary>
    /// While editing, keys that the text box did not use must not reach the
    /// window's shortcuts (Delete element, Cut/Copy/Paste elements, slide Undo/Redo,
    /// Select All elements, …). Formatting shortcuts (Ctrl+B/I/U, alignment, font
    /// size), Save, and F5 still go through and apply to the whole element.
    /// </summary>
    private void OnEditorKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            EndTextEdit();
            Focus(); // keep the element selected, like PowerPoint
            e.Handled = true;
            return;
        }
        if (IsEditorOwnedKey(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers))
            e.Handled = true;
    }

    /// <summary>Keys that belong to the text editor while it is open.</summary>
    internal static bool IsEditorOwnedKey(Key key, ModifierKeys modifiers)
    {
        switch (key)
        {
            case Key.Delete or Key.Back or Key.Enter or Key.Tab
                or Key.Left or Key.Right or Key.Up or Key.Down
                or Key.Home or Key.End or Key.PageUp or Key.PageDown:
                return true;
        }
        if (modifiers == ModifierKeys.Control || modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            return key is Key.A or Key.C or Key.V or Key.X or Key.Z or Key.Y;
        return false;
    }

    private void OnEditorLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Focus moved to the editor's own context menu, or the window was
        // deactivated (Alt+Tab, IME candidate window): keep editing; WPF gives
        // focus back to the editor when the menu closes or the window reactivates.
        if (e.NewFocus is null or System.Windows.Controls.ContextMenu or MenuItem) return;

        // A ribbon or status-bar button (Bold, Align, Grow Font, …) acts on the element
        // and must not end editing: give the focus back to the editor, as PowerPoint does.
        if (e.NewFocus is System.Windows.Controls.Primitives.ButtonBase && sender is TextBox box)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (_editBox == box && box.IsVisible) box.Focus();
            });
            return;
        }
        EndTextEdit();
    }

    /// <summary>Close the inline editor (Esc, click outside, selection change). The text is already committed.</summary>
    public void EndTextEdit()
    {
        if (!_isEditing || _editBox is null || _textBlock is null) return;
        _isEditing = false;
        var box = _editBox;
        _editBox = null;
        box.TextChanged -= OnEditorTextChanged;
        box.LostKeyboardFocus -= OnEditorLostKeyboardFocus;
        box.KeyDown -= OnEditorKeyDown;

        // Commit anything the last TextChanged did not (defensive; normally a no-op).
        var main = GetMainViewModel();
        if (main is not null && main.UpdateElementText(ViewModel, box.Text, pushUndo: !_editHasChanges))
            Modified?.Invoke();

        _root.Children.Remove(box);
        _textBlock.Visibility = Visibility.Visible;
        RefreshVisual();
    }
}
