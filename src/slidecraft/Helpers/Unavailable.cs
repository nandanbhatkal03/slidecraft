using System.Windows;
using System.Windows.Controls;

namespace slidecraft.Helpers;

/// <summary>
/// Marks a ribbon control as a placeholder for a PowerPoint feature this
/// version does not implement: the control stays in its PowerPoint position
/// but is disabled and shows the localized "Not available in this version"
/// tooltip (also while disabled). Usage: <c>h:Unavailable.Is="True"</c>.
/// </summary>
public static class Unavailable
{
    /// <summary>Resource key of the tooltip shown on unavailable controls.</summary>
    public const string TooltipKey = "Tip_NotAvailable";

    /// <summary>Identifies the <c>Is</c> attached property.</summary>
    public static readonly DependencyProperty IsProperty = DependencyProperty.RegisterAttached(
        "Is", typeof(bool), typeof(Unavailable), new PropertyMetadata(false, OnIsChanged));

    /// <summary>Gets whether the control is an unavailable placeholder.</summary>
    public static bool GetIs(DependencyObject element) => (bool)element.GetValue(IsProperty);

    /// <summary>Sets whether the control is an unavailable placeholder.</summary>
    public static void SetIs(DependencyObject element, bool value) => element.SetValue(IsProperty, value);

    private static void OnIsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not true) return;
        element.IsEnabled = false;
        ToolTipService.SetShowOnDisabled(element, true);
        element.SetResourceReference(FrameworkElement.ToolTipProperty, TooltipKey);
    }
}
