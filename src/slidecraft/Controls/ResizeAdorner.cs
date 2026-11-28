using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace slidecraft.Controls;

/// <summary>
/// Selection frame for a <see cref="DraggableElement"/>: a thin accent
/// border with 8 resize handles (4 corners, 4 sides). Corner handles resize
/// width and height, side handles resize one dimension. The change is
/// committed to the view model as one undo step when the mouse is released.
/// </summary>
internal sealed class ResizeAdorner : Adorner
{
    private const double HandleSize = 9;
    private const double MinSize = 20;

    /// <summary>Which edges a handle moves: (left, top, right, bottom).</summary>
    private readonly record struct Edges(bool Left, bool Top, bool Right, bool Bottom);

    private readonly VisualCollection _visuals;
    private readonly List<(Ellipse Handle, Edges Edges, double Fx, double Fy)> _handles = new();

    private bool _isDragging;
    private Point _dragStart;
    private double _origX, _origY, _origW, _origH;
    private Edges _active;

    /// <summary>Creates the frame and its 8 handles around <paramref name="element"/>.</summary>
    public ResizeAdorner(DraggableElement element) : base(element)
    {
        _visuals = new VisualCollection(this);
        // (fx, fy) = handle position as a fraction of width/height.
        AddHandle(new Edges(true, true, false, false), 0, 0, Cursors.SizeNWSE);
        AddHandle(new Edges(false, true, false, false), 0.5, 0, Cursors.SizeNS);
        AddHandle(new Edges(false, true, true, false), 1, 0, Cursors.SizeNESW);
        AddHandle(new Edges(false, false, true, false), 1, 0.5, Cursors.SizeWE);
        AddHandle(new Edges(false, false, true, true), 1, 1, Cursors.SizeNWSE);
        AddHandle(new Edges(false, false, false, true), 0.5, 1, Cursors.SizeNS);
        AddHandle(new Edges(true, false, false, true), 0, 1, Cursors.SizeNESW);
        AddHandle(new Edges(true, false, false, false), 0, 0.5, Cursors.SizeWE);
    }

    private DraggableElement Element => (DraggableElement)AdornedElement;

    private Brush Accent => Element.TryFindResource("App.Brush.Accent") as Brush ?? Brushes.OrangeRed;

    private void AddHandle(Edges edges, double fx, double fy, Cursor cursor)
    {
        var handle = new Ellipse
        {
            Width = HandleSize, Height = HandleSize,
            Fill = Brushes.White, Stroke = Accent, StrokeThickness = 1.25,
            Cursor = cursor
        };
        handle.MouseLeftButtonDown += (_, e) => BeginResize(handle, edges, e);
        handle.MouseMove += (_, e) => Resize(e);
        handle.MouseLeftButtonUp += (_, e) => EndResize(handle, e);
        _visuals.Add(handle);
        _handles.Add((handle, edges, fx, fy));
    }

    private void BeginResize(Ellipse handle, Edges edges, MouseButtonEventArgs e)
    {
        var el = Element;
        _active = edges;
        _isDragging = true;
        (_origX, _origY, _origW, _origH) = (Canvas.GetLeft(el), Canvas.GetTop(el), el.Width, el.Height);
        _dragStart = e.GetPosition(el.Parent as UIElement);
        handle.CaptureMouse();
        e.Handled = true;
    }

    private void Resize(MouseEventArgs e)
    {
        if (!_isDragging) return;
        var el = Element;
        var pos = e.GetPosition(el.Parent as UIElement);
        double dx = pos.X - _dragStart.X, dy = pos.Y - _dragStart.Y;

        if (_active.Right) el.Width = Math.Max(MinSize, _origW + dx);
        if (_active.Bottom) el.Height = Math.Max(MinSize, _origH + dy);
        if (_active.Left)
        {
            el.Width = Math.Max(MinSize, _origW - dx);
            Canvas.SetLeft(el, _origX + _origW - el.Width);
        }
        if (_active.Top)
        {
            el.Height = Math.Max(MinSize, _origH - dy);
            Canvas.SetTop(el, _origY + _origH - el.Height);
        }
        InvalidateArrange();
        InvalidateVisual();
    }

    private void EndResize(Ellipse handle, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        handle.ReleaseMouseCapture();

        var el = Element;
        double x = Canvas.GetLeft(el), y = Canvas.GetTop(el);
        if (Math.Abs(x - _origX) > 0.5 || Math.Abs(y - _origY) > 0.5 ||
            Math.Abs(el.Width - _origW) > 0.5 || Math.Abs(el.Height - _origH) > 0.5)
        {
            el.GetMainViewModel()?.PushUndoSnapshot();
            el.ViewModel.X = x;
            el.ViewModel.Y = y;
            el.ViewModel.Width = el.Width;
            el.ViewModel.Height = el.Height;
            el.NotifyModified();
        }
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override int VisualChildrenCount => _visuals.Count;

    /// <inheritdoc />
    protected override Visual GetVisualChild(int index) => _visuals[index];

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var w = AdornedElement.RenderSize.Width;
        var h = AdornedElement.RenderSize.Height;
        const double half = HandleSize / 2;
        foreach (var (handle, _, fx, fy) in _handles)
            handle.Arrange(new Rect(w * fx - half, h * fy - half, HandleSize, HandleSize));
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawRectangle(null, new Pen(Accent, 1), new Rect(AdornedElement.RenderSize));
}
