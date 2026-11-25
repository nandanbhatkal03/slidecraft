using System.Globalization;
using System.IO;
using System.Windows;

namespace slidecraft.Services;

/// <summary>
/// Singleton that manages UI string localisation via merged ResourceDictionaries.
/// Supports live language switching (English ↔ Kannada) and persists the
/// chosen language between application runs.
/// </summary>
public sealed class LocalizationService
{
    /// <summary>Lazy singleton instance.</summary>
    public static LocalizationService Instance { get; } = new();

    /// <summary>ISO language code currently active ("en" or "kn").</summary>
    public string CurrentLanguage { get; private set; } = "en";

    /// <summary>Raised after the active language changes.</summary>
    public event Action? LanguageChanged;

    /// <summary>Path to the file that persists the language choice.</summary>
    private static readonly string SettingsFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "slidecraft", "language.txt");

    /// <summary>Tracks the currently loaded string ResourceDictionary so it can be removed on swap.</summary>
    private ResourceDictionary? _currentDictionary;

    private LocalizationService() { }

    /// <summary>
    /// Switches the UI language by swapping the string ResourceDictionary.
    /// </summary>
    /// <param name="code">Language code: "en" or "kn".</param>
    public void SetLanguage(string code)
    {
        if (Application.Current is null) return;

        var uri = new Uri($"pack://application:,,,/Resources/Strings.{code}.xaml", UriKind.Absolute);
        var newDict = new ResourceDictionary { Source = uri };

        var mergedDicts = Application.Current.Resources.MergedDictionaries;

        // Remove the previously loaded string dictionary
        if (_currentDictionary is not null)
        {
            mergedDicts.Remove(_currentDictionary);
        }
        else
        {
            // On first call, find and remove the dictionary loaded from App.xaml
            var existing = mergedDicts.FirstOrDefault(d =>
                d.Source?.OriginalString?.Contains("Strings.") == true);
            if (existing is not null)
                mergedDicts.Remove(existing);
        }

        mergedDicts.Add(newDict);
        _currentDictionary = newDict;

        CurrentLanguage = code;

        // Update culture
        var culture = new CultureInfo(code == "kn" ? "kn-IN" : "en-US");
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;

        // Persist
        PersistLanguage(code);

        // Notify subscribers
        LanguageChanged?.Invoke();
    }

    /// <summary>
    /// Look up a localised string by resource key.
    /// Falls back to the key itself if the resource is missing.
    /// </summary>
    public string Get(string key)
        => Application.Current?.TryFindResource(key) as string ?? key;

    /// <summary>
    /// Loads the persisted language preference, defaulting to "en".
    /// </summary>
    public string LoadPersistedLanguage()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var lang = File.ReadAllText(SettingsFilePath).Trim();
                if (lang is "en" or "kn")
                    return lang;
            }
        }
        catch
        {
            // Ignore file read errors; fall back to default
        }
        return "en";
    }

    /// <summary>
    /// Persists the given language code to disk.
    /// </summary>
    private static void PersistLanguage(string code)
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsFilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsFilePath, code);
        }
        catch
        {
            // Best-effort persistence; don't crash on write failure
        }
    }
}
