using CommunityToolkit.Mvvm.ComponentModel;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// A choice shown in a ribbon gallery or drop-down (a layout, a transition,
/// a colour) whose label follows the UI language.
/// </summary>
/// <typeparam name="T">Type of the underlying value.</typeparam>
public sealed partial class LocalizedOption<T> : ObservableObject
{
    /// <summary>Creates an option.</summary>
    /// <param name="value">The value the option stands for.</param>
    /// <param name="labelKey">Resource key of the label.</param>
    /// <param name="glyph">Optional icon glyph code (Segoe Fluent Icons), e.g. "E8A5".</param>
    public LocalizedOption(T value, string labelKey, string? glyph = null)
    {
        Value = value;
        LabelKey = labelKey;
        Glyph = glyph;
    }

    /// <summary>The underlying value.</summary>
    public T Value { get; }

    /// <summary>Resource key of the label.</summary>
    public string LabelKey { get; }

    /// <summary>Icon glyph code, if any.</summary>
    public string? Glyph { get; }

    /// <summary>The icon as a character, for binding to a <c>TextBlock</c> in the icon font.</summary>
    public string GlyphText => Glyph is null ? "" : char.ConvertFromUtf32(Convert.ToInt32(Glyph, 16));

    /// <summary>The label in the current UI language.</summary>
    public string Label => LocalizationService.Instance.Get(LabelKey);

    /// <summary>Raise a change notification for <see cref="Label"/> after a language switch.</summary>
    public void RefreshLabel() => OnPropertyChanged(nameof(Label));
}
