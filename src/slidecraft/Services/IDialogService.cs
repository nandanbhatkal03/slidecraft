using slidecraft.ViewModels;

namespace slidecraft.Services;

/// <summary>
/// File dialogs, message boxes and the app's own dialogs, used by the view
/// model. Behind an interface so tests can simulate the user (choose a
/// file, cancel, answer a prompt) without showing any UI.
/// </summary>
public interface IDialogService
{
    /// <summary>Ask for a .pptx path to save to.</summary>
    /// <param name="initialPath">Path to pre-fill, or <c>null</c> for the localized default name.</param>
    /// <returns>The chosen path, or <c>null</c> if cancelled.</returns>
    string? ShowSaveDialog(string? initialPath = null);

    /// <summary>Ask for a .pptx file to open.</summary>
    /// <returns>The chosen path, or <c>null</c> if cancelled.</returns>
    string? ShowOpenDialog();

    /// <summary>Ask for an image file (PNG, JPG, GIF).</summary>
    /// <returns>The chosen path, or <c>null</c> if cancelled.</returns>
    string? ShowImageDialog();

    /// <summary>Show an information message identified by a resource key.</summary>
    void ShowInfo(string messageKey);

    /// <summary>Show an error message identified by a resource key, with optional technical detail.</summary>
    void ShowError(string messageKey, string? detail = null);

    /// <summary>Ask a Yes / No / Cancel question identified by a resource key.</summary>
    /// <returns><c>true</c> for Yes, <c>false</c> for No, <c>null</c> for Cancel.</returns>
    bool? ShowConfirm(string messageKey);

    /// <summary>Show the (modeless) Find / Replace dialog.</summary>
    /// <param name="findReplace">State and commands of the dialog.</param>
    /// <param name="replaceMode"><c>true</c> to show the Replace fields.</param>
    void ShowFindReplace(FindReplaceViewModel findReplace, bool replaceMode);

    /// <summary>Ask for a zoom percentage (10–400).</summary>
    /// <param name="currentPercent">Zoom shown when the dialog opens.</param>
    /// <returns>The chosen percentage, or <c>null</c> if cancelled.</returns>
    int? ShowZoomDialog(int currentPercent);

    /// <summary>Show the list of keyboard shortcuts.</summary>
    void ShowKeyboardShortcuts();

    /// <summary>Show the About dialog (name, version, libraries, licences).</summary>
    void ShowAbout();
}
