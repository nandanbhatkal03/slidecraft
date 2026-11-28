using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using slidecraft.Models;

namespace slidecraft.Controls;

/// <summary>
/// Plays a slide transition (Fade, Push, Wipe) on a 960 × 540 slide visual.
/// Used by the slideshow and by Transitions &gt; Preview on the editing canvas.
/// </summary>
public static class TransitionAnimator
{
    /// <summary>Length of every transition.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(450);

    /// <summary>Animate <paramref name="target"/> coming in with <paramref name="transition"/>.</summary>
    public static void Play(UIElement target, TransitionType transition)
    {
        Reset(target);
        var width = SlideRenderer.SlideWidth;
        var height = SlideRenderer.SlideHeight;

        switch (transition)
        {
            case TransitionType.Fade:
                target.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, Duration));
                break;

            case TransitionType.Push:
                var translate = new TranslateTransform(width, 0);
                target.RenderTransform = translate;
                translate.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(width, 0, Duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                break;

            case TransitionType.Wipe:
                var clip = new RectangleGeometry(new Rect(0, 0, 0, height));
                target.Clip = clip;
                var wipe = new RectAnimation(new Rect(0, 0, 0, height), new Rect(0, 0, width, height), Duration);
                wipe.Completed += (_, _) => target.Clip = null;
                clip.BeginAnimation(RectangleGeometry.RectProperty, wipe);
                break;
        }
    }

    /// <summary>Stop any running transition and show the target normally.</summary>
    public static void Reset(UIElement target)
    {
        target.BeginAnimation(UIElement.OpacityProperty, null);
        target.Opacity = 1.0;
        target.RenderTransform = Transform.Identity;
        target.Clip = null;
    }
}
