using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// View &gt; Zoom dialog: preset percentages or a typed value (10–400 %).
/// Pure dialog UI; the chosen value is applied by <see cref="MainViewModel"/>.
/// </summary>
public partial class ZoomWindow : Window
{
    /// <summary>The percentage chosen when the dialog closes with OK.</summary>
    public int SelectedPercent { get; private set; }

    /// <summary>Creates the dialog showing <paramref name="currentPercent"/>.</summary>
    public ZoomWindow(int currentPercent)
    {
        InitializeComponent();
        SelectedPercent = currentPercent;
        PercentBox.Text = currentPercent.ToString(CultureInfo.CurrentCulture);
        foreach (var radio in Presets.Children.OfType<RadioButton>())
            radio.IsChecked = (string)radio.Tag == currentPercent.ToString(CultureInfo.InvariantCulture);
        Loaded += (_, _) => PercentBox.Focus();
    }

    private void OnPresetChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag }) PercentBox.Text = tag;
    }

    private void OnPercentPreviewTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsDigit);

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(PercentBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var percent)
            && percent >= MainViewModel.MinZoom && percent <= MainViewModel.MaxZoom)
        {
            SelectedPercent = percent;
            DialogResult = true;
            return;
        }
        RangeHint.Foreground = (System.Windows.Media.Brush)FindResource("App.Brush.Accent");
        PercentBox.Focus();
        PercentBox.SelectAll();
    }
}
