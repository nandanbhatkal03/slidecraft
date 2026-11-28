using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// Full-screen slideshow window. Navigates slides with arrow keys and
/// mouse clicks; closes on Escape. Renders each slide's elements as
/// static visuals via <see cref="Controls.SlideRenderer"/> (empty placeholders are not shown).
/// </summary>
public partial class SlideshowWindow : Window
{
    private readonly List<SlideViewModel> _slides;
    private int _currentIndex;

    /// <summary>Creates a slideshow starting at the given slide index.</summary>
    public SlideshowWindow(IList<SlideViewModel> slides, int startIndex)
    {
        InitializeComponent();
        _slides = new List<SlideViewModel>(slides);
        _currentIndex = Math.Clamp(startIndex, 0, Math.Max(0, _slides.Count - 1));
        Loaded += (_, _) => RenderSlide();
    }

    // ── Navigation ───────────────────────────────────────────────────

    /// <summary>Handle keyboard navigation and Escape to close.</summary>
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Right:
            case Key.Down:
            case Key.Space:
            case Key.PageDown:
                GoNext();
                break;
            case Key.Left:
            case Key.Up:
            case Key.PageUp:
                GoPrevious();
                break;
            case Key.Home:
                _currentIndex = 0;
                RenderSlide();
                break;
            case Key.End:
                _currentIndex = _slides.Count - 1;
                RenderSlide();
                break;
            case Key.Escape:
                Close();
                break;
        }
        e.Handled = true;
    }

    /// <summary>Advance to next slide on mouse click.</summary>
    private void OnMouseClick(object sender, MouseButtonEventArgs e)
    {
        GoNext();
        e.Handled = true;
    }

    private void GoNext()
    {
        if (_currentIndex < _slides.Count - 1)
        {
            _currentIndex++;
            RenderSlide();
        }
        else
        {
            Close(); // end of slideshow
        }
    }

    private void GoPrevious()
    {
        if (_currentIndex > 0)
        {
            _currentIndex--;
            RenderSlide();
        }
    }

    // ── Rendering ────────────────────────────────────────────────────

    /// <summary>Render the current slide's elements onto the canvas.</summary>
    private void RenderSlide()
    {
        SlideCanvas.Children.Clear();
        if (_currentIndex < 0 || _currentIndex >= _slides.Count) return;

        var slide = _slides[_currentIndex];
        Controls.SlideRenderer.Render(SlideCanvas, slide);

        Controls.TransitionAnimator.Play(SlideCanvas, slide.Transition);
    }
}
