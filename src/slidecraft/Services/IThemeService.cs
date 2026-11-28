namespace slidecraft.Services;

/// <summary>Applies the light or dark colour theme to the running application.</summary>
public interface IThemeService
{
    /// <summary>Apply <paramref name="mode"/>. <see cref="ThemeMode.System"/> follows Windows, including later changes.</summary>
    void Apply(ThemeMode mode);

    /// <summary>Whether the theme currently on screen is dark.</summary>
    bool IsDark { get; }
}
