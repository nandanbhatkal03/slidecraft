namespace slidecraft.Services;

/// <summary>Loads and saves <see cref="AppSettings"/>.</summary>
public interface ISettingsService
{
    /// <summary>The current settings. Changes reach disk after <see cref="Save"/>.</summary>
    AppSettings Settings { get; }

    /// <summary>Persist <see cref="Settings"/> (best effort; never throws).</summary>
    void Save();

    /// <summary>Move <paramref name="path"/> to the top of the recent-files list and save.</summary>
    void AddRecentFile(string path);
}
