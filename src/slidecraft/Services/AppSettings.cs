namespace slidecraft.Services;

/// <summary>User preferences persisted between runs (theme and recent files).</summary>
/// <remarks>The UI language is persisted separately by <see cref="LocalizationService"/>.</remarks>
public sealed class AppSettings
{
    /// <summary>Maximum number of entries kept in <see cref="RecentFiles"/>.</summary>
    public const int MaxRecentFiles = 10;

    /// <summary>Chosen colour theme.</summary>
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    /// <summary>Most recently opened or saved presentations, newest first.</summary>
    public List<string> RecentFiles { get; set; } = new();
}
