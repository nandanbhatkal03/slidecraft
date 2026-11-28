using slidecraft.Services;

namespace slidecraft.Tests;

/// <summary>
/// Scripted stand-in for the user: returns pre-set answers to file dialogs
/// and prompts, and records every message box the view model shows.
/// A <c>null</c> path simulates the user pressing Cancel.
/// </summary>
internal sealed class FakeDialogService : IDialogService
{
    /// <summary>Path returned by the next Save dialog (<c>null</c> = Cancel).</summary>
    public string? SavePath { get; set; }

    /// <summary>Path returned by the next Open dialog (<c>null</c> = Cancel).</summary>
    public string? OpenPath { get; set; }

    /// <summary>Path returned by the next Image dialog (<c>null</c> = Cancel).</summary>
    public string? ImagePath { get; set; }

    /// <summary>Answer to Yes/No/Cancel prompts (<c>null</c> = Cancel).</summary>
    public bool? ConfirmAnswer { get; set; } = false;

    /// <summary>Resource keys of every info message shown.</summary>
    public List<string> Infos { get; } = new();

    /// <summary>Resource keys of every error message shown.</summary>
    public List<string> Errors { get; } = new();

    /// <summary>Resource keys of every confirmation prompt shown.</summary>
    public List<string> Confirms { get; } = new();

    public string? ShowSaveDialog(string? initialPath = null) => SavePath;
    public string? ShowOpenDialog() => OpenPath;
    public string? ShowImageDialog() => ImagePath;
    public void ShowInfo(string messageKey) => Infos.Add(messageKey);
    public void ShowError(string messageKey, string? detail = null) => Errors.Add(messageKey);

    public bool? ShowConfirm(string messageKey)
    {
        Confirms.Add(messageKey);
        return ConfirmAnswer;
    }

    /// <summary>Find/Replace dialogs requested: true = Replace mode.</summary>
    public List<bool> FindReplaceRequests { get; } = new();

    /// <summary>Value returned by the Zoom dialog (<c>null</c> = Cancel).</summary>
    public int? ZoomAnswer { get; set; }

    /// <summary>Names of the informational dialogs shown ("Shortcuts", "About").</summary>
    public List<string> InfoDialogs { get; } = new();

    public void ShowFindReplace(slidecraft.ViewModels.FindReplaceViewModel findReplace, bool replaceMode) =>
        FindReplaceRequests.Add(replaceMode);

    public int? ShowZoomDialog(int currentPercent) => ZoomAnswer;

    public void ShowKeyboardShortcuts() => InfoDialogs.Add("Shortcuts");

    public void ShowAbout() => InfoDialogs.Add("About");
}
