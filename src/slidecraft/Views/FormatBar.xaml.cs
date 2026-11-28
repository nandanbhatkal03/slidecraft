using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// Code-behind for the format bar user control.
/// Handles font size and colour changes from the ComboBoxes
/// and forwards them to the selected element ViewModel.
/// </summary>
public partial class FormatBar : UserControl
{
    private bool _suppressEvents;

    /// <summary>Creates the format bar.</summary>
    public FormatBar()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sync the font size and colour ComboBoxes to the selected element's values.
    /// Called by the parent window whenever the selection changes.
    /// </summary>
    public void SyncToSelection(ElementViewModel? element)
    {
        _suppressEvents = true;
        try
        {
            if (element is { IsText: true })
            {
                // Font size
                FontSizeCombo.Text = element.FontSize.ToString("0");

                // Colour
                var hex = element.ColorHex.ToUpperInvariant();
                foreach (ComboBoxItem item in ColorCombo.Items)
                {
                    var tag = (item.Tag as string ?? "").TrimStart('#').ToUpperInvariant();
                    if (tag == hex)
                    {
                        ColorCombo.SelectedItem = item;
                        break;
                    }
                }
            }
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    /// <summary>Handle font size change from the ComboBox selection.</summary>
    private void OnFontSizeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        string? text = null;
        if (FontSizeCombo.SelectedItem is ComboBoxItem item)
            text = item.Content?.ToString();
        else
            text = FontSizeCombo.Text;

        ApplyFontSizeText(text);
    }

    /// <summary>Handle losing focus on the font size box (for typed numbers).</summary>
    private void OnFontSizeLostFocus(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        ApplyFontSizeText(FontSizeCombo.Text);
    }

    /// <summary>Handle Enter key in font size box.</summary>
    private void OnFontSizeKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            ApplyFontSizeText(FontSizeCombo.Text);
            e.Handled = true;
        }
    }

    /// <summary>Parse the typed or selected size and forward it to <see cref="MainViewModel.SetFontSizeCommand"/>.</summary>
    private void ApplyFontSizeText(string? text)
    {
        if (double.TryParse(text, out double size))
            GetMainViewModel()?.SetFontSizeCommand.Execute(size);
    }

    /// <summary>Handle colour change from the ComboBox.</summary>
    private void OnColorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (ColorCombo.SelectedItem is ComboBoxItem { Tag: string tag })
            GetMainViewModel()?.SetColorCommand.Execute(tag.TrimStart('#'));
    }

    /// <summary>Get the MainViewModel from the DataContext hierarchy.</summary>
    private MainViewModel? GetMainViewModel()
    {
        return DataContext as MainViewModel
            ?? (DataContext as FrameworkElement)?.DataContext as MainViewModel
            ?? Window.GetWindow(this)?.DataContext as MainViewModel;
    }
}
