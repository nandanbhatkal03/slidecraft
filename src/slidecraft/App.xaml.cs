using System.Windows;
using slidecraft.Services;
using slidecraft.ViewModels;
using slidecraft.Views;

namespace slidecraft;

/// <summary>
/// Application entry point. Restores the saved language and theme, then
/// creates the main window with its view model.
/// </summary>
public partial class App : Application
{
    /// <summary>Restore preferences and show the main window.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Helpers.InputDiagnostics.Install(); // TEMPORARY

        var localization = LocalizationService.Instance;
        localization.SetLanguage(localization.LoadPersistedLanguage());

        var settings = new SettingsService(SettingsService.DefaultFilePath);
        var theme = new ThemeService();
        theme.Apply(settings.Settings.Theme);

        var window = new MainWindow(new MainViewModel(settings, theme));
        MainWindow = window;
        window.Show();
    }
}
