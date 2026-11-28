using Microsoft.Win32;
using System.Windows;
using slidecraft.ViewModels;
using slidecraft.Views;

namespace slidecraft.Services;

/// <summary>
/// Win32 file dialogs, WPF message boxes and the app's own dialogs, all
/// owned by the main window. Behind <see cref="IDialogService"/> so tests
/// can replace it.
/// </summary>
public sealed class DialogService : IDialogService
{
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private FindReplaceWindow? _findReplaceWindow;

    private static Window? Owner => Application.Current?.MainWindow is { IsLoaded: true } w ? w : null;

    private static MessageBoxResult Show(string text, string caption, MessageBoxButton buttons, MessageBoxImage icon) =>
        Owner is { } owner
            ? MessageBox.Show(owner, text, caption, buttons, icon)
            : MessageBox.Show(text, caption, buttons, icon);

    private static string? ShowFileDialog(CommonDialog dialog)
    {
        var ok = Owner is { } owner ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return ok == true ? ((FileDialog)dialog).FileName : null;
    }

    /// <inheritdoc />
    public string? ShowSaveDialog(string? initialPath = null)
    {
        var dlg = new SaveFileDialog
        {
            Filter = _loc.Get("Dlg_PptxFilter"),
            DefaultExt = ".pptx",
            FileName = initialPath ?? _loc.Get("Dlg_DefaultFileName")
        };
        return ShowFileDialog(dlg);
    }

    /// <inheritdoc />
    public string? ShowOpenDialog()
    {
        var dlg = new OpenFileDialog
        {
            Filter = _loc.Get("Dlg_PptxFilter"),
            DefaultExt = ".pptx"
        };
        return ShowFileDialog(dlg);
    }

    /// <inheritdoc />
    public string? ShowImageDialog()
    {
        var dlg = new OpenFileDialog
        {
            Title = _loc.Get("Dlg_ImageTitle"),
            Filter = _loc.Get("Dlg_ImageFilter")
        };
        return ShowFileDialog(dlg);
    }

    /// <inheritdoc />
    public void ShowInfo(string messageKey)
    {
        var msg = _loc.Get(messageKey);
        var title = _loc.Get("AppTitle");
        Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <inheritdoc />
    public void ShowError(string messageKey, string? detail = null)
    {
        var msg = _loc.Get(messageKey);
        if (detail != null) msg += "\n\n" + detail;
        var title = _loc.Get("AppTitle");
        Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    /// <inheritdoc />
    public bool? ShowConfirm(string messageKey)
    {
        var msg = _loc.Get(messageKey);
        var title = _loc.Get("Msg_Confirm");
        var result = Show(msg, title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return result switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null
        };
    }

    /// <inheritdoc />
    public void ShowFindReplace(FindReplaceViewModel findReplace, bool replaceMode)
    {
        if (_findReplaceWindow is { IsVisible: true })
        {
            _findReplaceWindow.SetReplaceMode(replaceMode);
            _findReplaceWindow.Activate();
            return;
        }
        _findReplaceWindow = new FindReplaceWindow(findReplace, replaceMode) { Owner = Owner };
        _findReplaceWindow.Show();
    }

    /// <inheritdoc />
    public int? ShowZoomDialog(int currentPercent)
    {
        var dialog = new ZoomWindow(currentPercent) { Owner = Owner };
        return dialog.ShowDialog() == true ? dialog.SelectedPercent : null;
    }

    /// <inheritdoc />
    public void ShowKeyboardShortcuts() => new ShortcutsWindow { Owner = Owner }.ShowDialog();

    /// <inheritdoc />
    public void ShowAbout() => new AboutWindow { Owner = Owner }.ShowDialog();
}
