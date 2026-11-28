using System.Windows;
using slidecraft.Services;

namespace slidecraft;

/// <summary>
/// Application entry point. Loads the persisted language preference
/// on startup so the UI appears in the user's chosen language.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Called when the application starts. Restores the user's saved
    /// language preference (defaults to English).
    /// </summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var savedLang = LocalizationService.Instance.LoadPersistedLanguage();
        LocalizationService.Instance.SetLanguage(savedLang);
    }
}
