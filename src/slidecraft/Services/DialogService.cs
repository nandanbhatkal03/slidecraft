using Microsoft.Win32;
using System.Windows;

namespace slidecraft.Services;

/// <summary>
/// Thin wrapper around Win32 file dialogs and WPF message boxes,
/// making them mockable for tests and centralising filter strings.
/// </summary>
public sealed class DialogService : IDialogService
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    /// <inheritdoc />
    public string? ShowSaveDialog(string? initialPath = null)
    {
        var dlg = new SaveFileDialog
        {
            Filter = _loc.Get("Dlg_PptxFilter"),
            DefaultExt = ".pptx",
            FileName = initialPath ?? _loc.Get("Dlg_DefaultFileName")
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    /// <inheritdoc />
    public string? ShowOpenDialog()
    {
        var dlg = new OpenFileDialog
        {
            Filter = _loc.Get("Dlg_PptxFilter"),
            DefaultExt = ".pptx"
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    /// <inheritdoc />
    public string? ShowImageDialog()
    {
        var dlg = new OpenFileDialog
        {
            Title = _loc.Get("Dlg_ImageTitle"),
            Filter = _loc.Get("Dlg_ImageFilter")
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    /// <inheritdoc />
    public void ShowInfo(string messageKey)
    {
        var msg = _loc.Get(messageKey);
        var title = _loc.Get("AppTitle");
        MessageBox.Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <inheritdoc />
    public void ShowError(string messageKey, string? detail = null)
    {
        var msg = _loc.Get(messageKey);
        if (detail != null) msg += "\n\n" + detail;
        var title = _loc.Get("AppTitle");
        MessageBox.Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    /// <inheritdoc />
    public bool? ShowConfirm(string messageKey)
    {
        var msg = _loc.Get(messageKey);
        var title = _loc.Get("Msg_Confirm");
        var result = MessageBox.Show(msg, title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return result switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null
        };
    }
}
