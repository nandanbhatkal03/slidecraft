namespace slidecraft.Services;

/// <summary>Theme service that only records the requested mode; used when no WPF application is running (tests).</summary>
public sealed class NullThemeService : IThemeService
{
    /// <summary>The last mode passed to <see cref="Apply"/>.</summary>
    public ThemeMode? LastApplied { get; private set; }

    /// <inheritdoc />
    public bool IsDark => LastApplied == ThemeMode.Dark;

    /// <inheritdoc />
    public void Apply(ThemeMode mode) => LastApplied = mode;
}
