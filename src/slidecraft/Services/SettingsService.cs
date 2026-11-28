using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace slidecraft.Services;

/// <summary>
/// Stores <see cref="AppSettings"/> as JSON in
/// <c>%LOCALAPPDATA%\slidecraft\settings.json</c>. A missing or corrupt file
/// yields default settings; write failures are ignored.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string? _filePath;

    /// <summary>Default settings file location.</summary>
    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "slidecraft", "settings.json");

    /// <inheritdoc />
    public AppSettings Settings { get; }

    /// <summary>Creates the service and loads settings from <paramref name="filePath"/>.</summary>
    /// <param name="filePath">Settings file, or <c>null</c> to keep settings in memory only (tests).</param>
    public SettingsService(string? filePath)
    {
        _filePath = filePath;
        Settings = Load(filePath);
    }

    /// <inheritdoc />
    public void Save()
    {
        if (_filePath is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(Settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preferences are not critical; never crash on write failure.
        }
    }

    /// <inheritdoc />
    public void AddRecentFile(string path)
    {
        var full = Path.GetFullPath(path);
        var list = Settings.RecentFiles;
        list.RemoveAll(p => string.Equals(p, full, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, full);
        if (list.Count > AppSettings.MaxRecentFiles)
            list.RemoveRange(AppSettings.MaxRecentFiles, list.Count - AppSettings.MaxRecentFiles);
        Save();
    }

    private static AppSettings Load(string? filePath)
    {
        if (filePath is null || !File.Exists(filePath)) return new AppSettings();
        try
        {
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), JsonOptions);
            if (loaded is null) return new AppSettings();
            loaded.RecentFiles = (loaded.RecentFiles ?? new List<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Take(AppSettings.MaxRecentFiles).ToList();
            return loaded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }
}
