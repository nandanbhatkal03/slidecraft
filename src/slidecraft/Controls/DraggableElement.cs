using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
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

    private readonly Grid _root = new();
    private readonly Rectangle _placeholderOutline = new()
    {
        Stroke = Brushes.Gray, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 },
        IsHitTestVisible = false
    };
    private TextBlock? _textBlock;
    private TextBox? _editBox;
    private bool _isEditing;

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
                CommitTextEdit();
            }
        }
    }

    /// <summary>Creates the control for <paramref name="vm"/>.</summary>
    public DraggableElement(ElementViewModel vm)
    {
        ViewModel = vm;
        DataContext = vm;
        Focusable = true;
        Background = Brushes.Transparent; // hit-testable everywhere inside the box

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

        _placeholderOutline.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        _textBlock.Text = empty ? LocalizationService.Instance.Get(vm.PromptKey) : vm.Text;
        _textBlock.Foreground = empty ? Brushes.Gray : SlideRenderer.BrushFromHex(vm.ColorHex);
        _textBlock.FontSize = vm.FontSize;
        _textBlock.FontFamily = vm.FontFamilyValue;
        _textBlock.FontWeight = vm.Bold ? FontWeights.Bold : FontWeights.Normal;
        _textBlock.FontStyle = vm.Italic ? FontStyles.Italic : FontStyles.Normal;
        _textBlock.TextDecorations = empty ? null : vm.TextDecorationsValue;
        _textBlock.TextAlignment = empty && vm.Alignment == Models.TextAlign.Left && vm.PlaceholderType != Models.PlaceholderType.Body
            ? TextAlignment.Center : vm.TextAlignmentValue;
        _textBlock.VerticalAlignment = vm.VerticalAlignmentValue;
        _textBlock.Padding = ElementViewModel.TextPadding;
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
            BeginTextEdit();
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
        if (_isEditing && e.Key == Key.Escape)
        {
            CommitTextEdit();
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && _isSelected && !_isEditing)
        {
            DeleteRequested?.Invoke(this);
            e.Handled = true;
        }
    }

    // ── Inline text editing ──────────────────────────────────────────

    private void BeginTextEdit()
    {
        if (_isEditing || _textBlock is null) return;
        _isEditing = true;
        var vm = ViewModel;
        _editBox = new TextBox
        {
            Text = vm.Text,
            FontSize = vm.FontSize,
            FontFamily = vm.FontFamilyValue,
            FontWeight = vm.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = vm.Italic ? FontStyles.Italic : FontStyles.Normal,
            TextDecorations = vm.TextDecorationsValue,
            TextAlignment = vm.TextAlignmentValue,
            VerticalContentAlignment = vm.VerticalAlignmentValue,
            Foreground = SlideRenderer.BrushFromHex(vm.ColorHex),
            CaretBrush = Brushes.Black,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = ElementViewModel.TextPadding
        };
        _editBox.LostKeyboardFocus += (_, e) => { System.Diagnostics.Debug.WriteLine($"[edit] lostfocus -> {Helpers.InputDiagnostics.Describe(e.NewFocus)}"); CommitTextEdit(); }; // TEMPORARY log
        _textBlock.Visibility = Visibility.Hidden;
        _placeholderOutline.Visibility = vm.IsPlaceholder ? Visibility.Visible : Visibility.Collapsed;
        _root.Children.Add(_editBox);
        var focused = _editBox.Focus();
        System.Diagnostics.Debug.WriteLine($"[edit] begin focusOk={focused} isVisible={_editBox.IsVisible} kbFocus={Helpers.InputDiagnostics.Describe(Keyboard.FocusedElement)}"); // TEMPORARY
        _editBox.TextChanged += (_, _) => System.Diagnostics.Debug.WriteLine($"[edit] textchanged '{_editBox?.Text}'"); // TEMPORARY
        _editBox.CaretIndex = _editBox.Text.Length;
    }

    private void CommitTextEdit()
    {
        if (!_isEditing || _editBox == null || _textBlock is null) return;
        _isEditing = false;
        System.Diagnostics.Debug.WriteLine($"[edit] commit '{_editBox.Text}' {Environment.StackTrace}"); // TEMPORARY
        var text = _editBox.Text.Replace("\r\n", "\n");
        _root.Children.Remove(_editBox);
        _editBox = null;
        _textBlock.Visibility = Visibility.Visible;

        if (ViewModel.Text != text)
        {
            GetMainViewModel()?.PushUndoSnapshot();
            ViewModel.Text = text;
            Modified?.Invoke();
        }
        RefreshVisual();
    }
}
