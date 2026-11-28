using System.Globalization;
using System.IO;
using System.Windows;

namespace slidecraft.Services;

/// <summary>
/// Singleton that manages UI string localisation via merged ResourceDictionaries.
/// Supports live language switching (English ↔ Kannada) and persists the
/// chosen language between application runs.
/// </summary>
/// <remarks>
/// When a WPF <see cref="Application"/> is running, string dictionaries are
/// merged into <c>Application.Current.Resources</c> so every
/// <c>{DynamicResource}</c> in XAML updates instantly. Without an application
/// (unit tests) the service keeps its own private resource host so
/// <see cref="Get"/> still returns the active language's strings.
/// </remarks>
public sealed class LocalizationService
{
    /// <summary>Code for English.</summary>
    public const string English = "en";

    /// <summary>Code for Kannada.</summary>
    public const string Kannada = "kn";

    /// <summary>Language codes the application ships string dictionaries for.</summary>
    public static IReadOnlyList<string> SupportedLanguages { get; } = new[] { English, Kannada };

    /// <summary>The application-wide instance, persisting to the user's local app-data folder.</summary>
    public static LocalizationService Instance { get; } = new(DefaultSettingsFilePath);

    /// <summary>ISO language code currently active ("en" or "kn").</summary>
    public string CurrentCulture { get; private set; } = English;

    /// <summary>The language the toolbar toggle switches to (the one that is not active).</summary>
    public string OtherLanguage => CurrentCulture == English ? Kannada : English;

    /// <summary>Raised after the active language changes.</summary>
    public event Action? LanguageChanged;

    private static string DefaultSettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "slidecraft", "language.txt");

    private readonly string _settingsFilePath;

    /// <summary>Resource host used when no WPF application is running.</summary>
    private readonly ResourceDictionary _fallbackHost = new();

    /// <summary>The string dictionary currently merged, so it can be removed on swap.</summary>
    private ResourceDictionary? _currentDictionary;

    /// <summary>Creates a service that persists the language choice to <paramref name="settingsFilePath"/>.</summary>
    /// <param name="settingsFilePath">File storing the chosen language code. Tests pass a temp path.</param>
    internal LocalizationService(string settingsFilePath)
    {
        _settingsFilePath = settingsFilePath;
    }

    /// <summary>
    /// Switches the UI language by swapping the string ResourceDictionary.
    /// Because all labels use <c>DynamicResource</c>, the UI updates instantly.
    /// The choice is persisted so the next run starts in the same language.
    /// </summary>
    /// <param name="code">Language code: "en" or "kn".</param>
    /// <exception cref="ArgumentException">The code is not one of <see cref="SupportedLanguages"/>.</exception>
    public void SetLanguage(string code)
    {
        if (!SupportedLanguages.Contains(code))
            throw new ArgumentException($"Unsupported language code '{code}'.", nameof(code));

        SwapStringDictionary(LoadStringDictionary(code));

        CurrentCulture = code;
        CultureInfo.CurrentUICulture = new CultureInfo(code == Kannada ? "kn-IN" : "en-US");

        PersistLanguage(code);
        LanguageChanged?.Invoke();
    }

    /// <summary>Switches to whichever language is not currently active.</summary>
    public void ToggleLanguage() => SetLanguage(OtherLanguage);

    /// <summary>
    /// Look up a localised string by resource key.
    /// Falls back to the key itself if the resource is missing.
    /// </summary>
    /// <param name="key">Resource key, e.g. <c>"Cmd_Save"</c>.</param>
    public string Get(string key)
    {
        var value = Application.Current is { } app
            ? app.TryFindResource(key)
            : _fallbackHost[key];
        return value as string ?? key;
    }

    /// <summary>Loads the persisted language preference, defaulting to "en".</summary>
    public string LoadPersistedLanguage()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                var lang = File.ReadAllText(_settingsFilePath).Trim();
                if (SupportedLanguages.Contains(lang))
                    return lang;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Unreadable settings are not fatal; fall back to the default.
        }
        return English;
    }

    /// <summary>Component URI of the compiled string dictionary for <paramref name="code"/>.</summary>
    /// <remarks>Assembly-qualified so it resolves from any entry assembly, including the test host.</remarks>
    public static Uri GetDictionaryUri(string code) =>
        new($"/slidecraft;component/Resources/Strings.{code}.xaml", UriKind.Relative);

    /// <summary>
    /// Returns <c>true</c> if the given text contains any Kannada
    /// Unicode characters (U+0C80 – U+0CFF).
    /// </summary>
    public static bool ContainsKannada(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (var ch in text)
        {
            if (IsKannadaChar(ch))
                return true;
        }
        return false;
    }

    /// <summary>Returns <c>true</c> if <paramref name="ch"/> lies in the Kannada block (U+0C80 – U+0CFF).</summary>
    public static bool IsKannadaChar(char ch) => ch is >= 'ಀ' and <= '೿';

    // ── Private helpers ──────────────────────────────────────────────

    /// <summary>
    /// Loads the compiled dictionary with <see cref="Application.LoadComponent(Uri)"/>
    /// rather than <c>Source = pack://…</c>: the pack URI scheme is only
    /// registered once a WPF Application exists, which is not the case in tests.
    /// </summary>
    private static ResourceDictionary LoadStringDictionary(string code) =>
        (ResourceDictionary)Application.LoadComponent(GetDictionaryUri(code));

    /// <summary>Replaces the active string dictionary in the resource host with <paramref name="newDict"/>.</summary>
    private void SwapStringDictionary(ResourceDictionary newDict)
    {
        var merged = (Application.Current?.Resources ?? _fallbackHost).MergedDictionaries;

        if (_currentDictionary is not null)
            merged.Remove(_currentDictionary);

        // Remove any string dictionary declared statically (e.g. the English one in App.xaml).
        foreach (var stale in merged.Where(IsStringDictionary).ToList())
            merged.Remove(stale);

        merged.Add(newDict);
        _currentDictionary = newDict;
    }

    private static bool IsStringDictionary(ResourceDictionary d) =>
        d.Source?.OriginalString.Contains("/Strings.", StringComparison.OrdinalIgnoreCase) == true
        || d.Source?.OriginalString.StartsWith("Strings.", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Persists the given language code to disk (best effort).</summary>
    private void PersistLanguage(string code)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
            File.WriteAllText(_settingsFilePath, code);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort persistence; never crash on write failure.
        }
    }
}
