using System.Windows;
using System.Windows.Media;
using ControlzEx.Theming;
using Microsoft.Win32;

namespace slidecraft.Services;

/// <summary>
/// Applies a Fluent.Ribbon light or dark theme generated at runtime with the
/// PowerPoint-style accent colour, plus the brushes used by the editor panes
/// (thumbnails, slide workspace, notes). In <see cref="ThemeMode.System"/> it
/// follows the Windows app-mode setting, including changes while running.
/// </summary>
public sealed class ThemeService : IThemeService
{
    /// <summary>Accent colour for the selected ribbon tab and selected thumbnail (#C43E1C).</summary>
    public static readonly Color AccentColor = Color.FromRgb(0xC4, 0x3E, 0x1C);

    private ThemeMode _mode = ThemeMode.System;
    private bool _listening;

    /// <inheritdoc />
    public bool IsDark { get; private set; }

    /// <inheritdoc />
    public void Apply(ThemeMode mode)
    {
        _mode = mode;
        var app = Application.Current;
        if (app is null) return;

        IsDark = mode switch
        {
            ThemeMode.Light => false,
            ThemeMode.Dark => true,
            _ => !WindowsUsesLightTheme()
        };

        var baseColor = IsDark ? ThemeManager.BaseColorDark : ThemeManager.BaseColorLight;
        var theme = RuntimeThemeGenerator.Current.GenerateRuntimeTheme(baseColor, AccentColor);
        if (theme is not null)
            ThemeManager.Current.ChangeTheme(app, theme);

        ApplyAppBrushes(app.Resources, IsDark);

        if (!_listening)
        {
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            _listening = true;
        }
    }

    /// <summary>Re-apply when Windows switches light/dark while the app follows the system.</summary>
    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (_mode != ThemeMode.System || e.Category != UserPreferenceCategory.General) return;
        Application.Current?.Dispatcher.BeginInvoke(() => Apply(ThemeMode.System));
    }

    /// <summary>Reads <c>AppsUseLightTheme</c> from the registry (defaults to light).</summary>
    private static bool WindowsUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is not int value || value != 0;
        }
        catch (System.Security.SecurityException)
        {
            return true;
        }
    }

    /// <summary>Set the <c>App.Brush.*</c> resources used by the editor panes.</summary>
    private static void ApplyAppBrushes(ResourceDictionary resources, bool dark)
    {
        void Set(string key, string lightHex, string darkHex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? darkHex : lightHex));
            brush.Freeze();
            resources[key] = brush;
        }

        Set("App.Brush.Workspace", "#E6E6E6", "#1F1F1F");      // area around the slide
        Set("App.Brush.Pane", "#F3F3F3", "#292929");           // thumbnails, notes, status bar
        Set("App.Brush.PaneForeground", "#262626", "#E6E6E6");
        Set("App.Brush.PaneSubtle", "#616161", "#ADADAD");     // slide numbers, hints
        Set("App.Brush.Border", "#D1D1D1", "#404040");
        Set("App.Brush.Notes", "#FFFFFF", "#262626");
        Set("App.Brush.Hover", "#E0E0E0", "#3A3A3A");
        Set("App.Brush.Grid", "#33808080", "#33808080");       // gridlines on the slide

        var accent = new SolidColorBrush(AccentColor);
        accent.Freeze();
        resources["App.Brush.Accent"] = accent;
    }
}
