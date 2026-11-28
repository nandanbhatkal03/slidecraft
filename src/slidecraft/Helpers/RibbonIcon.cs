using System.ComponentModel;
using System.Windows;

namespace slidecraft.Helpers;

/// <summary>
/// Attached property that gives a Fluent.Ribbon control its small (16 px)
/// and large (32 px) icon from one icon-font glyph code, so ribbon XAML can
/// write <c>h:RibbonIcon.Glyph="E77F"</c> instead of two icon elements.
/// The icons follow the control's foreground (light/dark theme, disabled state).
/// </summary>
public static class RibbonIcon
{
    /// <summary>Identifies the <c>Glyph</c> attached property.</summary>
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.RegisterAttached(
        "Glyph", typeof(string), typeof(RibbonIcon), new PropertyMetadata(null, OnGlyphChanged));

    /// <summary>Gets the glyph code.</summary>
    public static string? GetGlyph(DependencyObject element) => (string?)element.GetValue(GlyphProperty);

    /// <summary>Sets the glyph code (hexadecimal, e.g. "E77F").</summary>
    public static void SetGlyph(DependencyObject element, string? value) => element.SetValue(GlyphProperty, value);

    private static void OnGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not string code || code.Length == 0) return;
        SetIcon(d, "Icon", code, 16);
        SetIcon(d, "MediumIcon", code, 24);
        SetIcon(d, "LargeIcon", code, 32);
    }

    /// <summary>Set the named icon dependency property if the control has one.</summary>
    private static void SetIcon(DependencyObject d, string property, string code, double size)
    {
        var descriptor = DependencyPropertyDescriptor.FromName(property, d.GetType(), d.GetType());
        if (descriptor is not null && !descriptor.IsReadOnly)
            d.SetValue(descriptor.DependencyProperty, GlyphExtension.Create(code, size));
    }
}
