using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using slidecraft.ViewModels;

namespace slidecraft.Controls;

/// <summary>
/// A scaled, read-only picture of a slide for the thumbnail pane and the
/// slide sorter. Re-renders (coalesced) whenever an element on the slide
/// is added, removed or edited.
/// </summary>
public sealed class SlidePreview : ContentControl
{
    /// <summary>Identifies the <see cref="Slide"/> dependency property.</summary>
    public static readonly DependencyProperty SlideProperty = DependencyProperty.Register(
        nameof(Slide), typeof(SlideViewModel), typeof(SlidePreview),
        new PropertyMetadata(null, (d, e) => ((SlidePreview)d).OnSlideChanged(e.OldValue as SlideViewModel)));

    private readonly Canvas _canvas = new()
    {
        Width = SlideRenderer.SlideWidth,
        Height = SlideRenderer.SlideHeight,
        Background = Brushes.White,
        ClipToBounds = true,
        IsHitTestVisible = false
    };

    private readonly HashSet<ElementViewModel> _watched = new();
    private bool _renderQueued;

    /// <summary>The slide to draw.</summary>
    public SlideViewModel? Slide
    {
        get => (SlideViewModel?)GetValue(SlideProperty);
        set => SetValue(SlideProperty, value);
    }

    /// <summary>Creates the preview.</summary>
    public SlidePreview()
    {
        Content = new Viewbox { Stretch = Stretch.Uniform, Child = _canvas };
        Loaded += (_, _) => Attach(Slide);
        Unloaded += (_, _) => Detach(Slide);
    }

    private void OnSlideChanged(SlideViewModel? old)
    {
        Detach(old);
        Attach(Slide);
    }

    private void Attach(SlideViewModel? slide)
    {
        if (slide is null) return;
        slide.Elements.CollectionChanged -= OnElementsChanged;
        slide.Elements.CollectionChanged += OnElementsChanged;
        WatchElements(slide);
        QueueRender();
    }

    private void Detach(SlideViewModel? slide)
    {
        if (slide is not null) slide.Elements.CollectionChanged -= OnElementsChanged;
        foreach (var e in _watched) e.PropertyChanged -= OnElementPropertyChanged;
        _watched.Clear();
    }

    private void WatchElements(SlideViewModel slide)
    {
        foreach (var e in _watched) e.PropertyChanged -= OnElementPropertyChanged;
        _watched.Clear();
        foreach (var e in slide.Elements)
        {
            e.PropertyChanged += OnElementPropertyChanged;
            _watched.Add(e);
        }
    }

    private void OnElementsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Slide is not null) WatchElements(Slide);
        QueueRender();
    }

    private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ElementViewModel.IsSelected)) QueueRender();
    }

    /// <summary>Render once after the current burst of changes.</summary>
    private void QueueRender()
    {
        if (_renderQueued) return;
        _renderQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _renderQueued = false;
            if (Slide is { } slide) SlideRenderer.Render(_canvas, slide);
            else _canvas.Children.Clear();
        });
    }
}
