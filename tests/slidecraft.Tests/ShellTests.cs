using System.IO;
using slidecraft.Services;
using slidecraft.ViewModels;
using Xunit;

namespace slidecraft.Tests;

/// <summary>
/// Tests for the Fluent window shell: title-bar command search, window
/// title, theme choice persistence and the recent-files list.
/// </summary>
public sealed class ShellTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FakeDialogService _dialogs = new();

    /// <summary>Create a temp folder for settings files.</summary>
    public ShellTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "slidecraft_shell_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>Delete the temp folder.</summary>
    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private MainViewModel NewViewModel(ISettingsService? settings = null, IThemeService? theme = null) =>
        new(new PptxService(), _dialogs, settings, theme);

    // ── Command search ───────────────────────────────────────────────

    /// <summary>Typing a word lists the commands whose label or key contains it.</summary>
    [Fact]
    public void Palette_Query_FiltersByLabelOrKey()
    {
        var vm = NewViewModel();

        vm.Palette.Query = "save";

        Assert.True(vm.Palette.IsOpen);
        Assert.Contains(vm.Palette.Results, r => r.LabelKey == "Cmd_Save");
        Assert.Contains(vm.Palette.Results, r => r.LabelKey == "Cmd_SaveAs");
        Assert.DoesNotContain(vm.Palette.Results, r => r.LabelKey == "Cmd_Open");
    }

    /// <summary>Every word of a multi-word query must match.</summary>
    [Fact]
    public void Palette_MultiWordQuery_RequiresAllWords()
    {
        var vm = NewViewModel();

        vm.Palette.Query = "slide dup";

        Assert.Equal(new[] { "Cmd_DuplicateSlide" }, vm.Palette.Results.Select(r => r.LabelKey));
    }

    /// <summary>Running a result executes its command and clears the search.</summary>
    [Fact]
    public void Palette_Run_ExecutesCommandAndClears()
    {
        var vm = NewViewModel();
        vm.Palette.Query = "duplicate";

        vm.Palette.RunCommand.Execute(null);

        Assert.Equal(2, vm.Slides.Count);
        Assert.Equal("", vm.Palette.Query);
        Assert.False(vm.Palette.IsOpen);
    }

    /// <summary>A query that matches nothing reports no results.</summary>
    [Fact]
    public void Palette_NoMatch_HasNoResults()
    {
        var vm = NewViewModel();

        vm.Palette.Query = "zzzz-nothing";

        Assert.Empty(vm.Palette.Results);
        Assert.True(vm.Palette.HasNoResults);
    }

    // ── Window title ─────────────────────────────────────────────────

    /// <summary>The title shows the default name, a "*" when dirty, and the file name once saved.</summary>
    [Fact]
    public void WindowTitle_TracksNameAndDirtyState()
    {
        var vm = NewViewModel();
        Assert.Equal("Doc_DefaultName - AppTitle", vm.WindowTitle); // keys: no dictionary loaded in tests

        vm.AddTextBoxCommand.Execute(null);
        Assert.Equal("Doc_DefaultName* - AppTitle", vm.WindowTitle);

        _dialogs.SavePath = Path.Combine(_tempDir, "Quarterly.pptx");
        vm.SaveCommand.Execute(null);
        Assert.Equal("Quarterly - AppTitle", vm.WindowTitle);
    }

    // ── Theme ────────────────────────────────────────────────────────

    /// <summary>Choosing a theme applies it and persists it for the next run.</summary>
    [Fact]
    public void SetTheme_AppliesAndPersists()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        var theme = new NullThemeService();
        var vm = NewViewModel(new SettingsService(path), theme);

        vm.SetThemeCommand.Execute(ThemeMode.Dark);

        Assert.Equal(ThemeMode.Dark, theme.LastApplied);
        Assert.True(vm.IsThemeDark);
        Assert.Equal(ThemeMode.Dark, new SettingsService(path).Settings.Theme);
    }

    /// <summary>A corrupt settings file falls back to defaults instead of crashing.</summary>
    [Fact]
    public void Settings_CorruptFile_UsesDefaults()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        File.WriteAllText(path, "{ not json");

        var settings = new SettingsService(path).Settings;

        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Empty(settings.RecentFiles);
    }

    // ── Recent files ─────────────────────────────────────────────────

    /// <summary>Saving adds the file to Recent; the list keeps the newest 10 without duplicates.</summary>
    [Fact]
    public void RecentFiles_NewestFirst_NoDuplicates_MaxTen()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var vm = NewViewModel(new SettingsService(settingsPath));

        for (int i = 0; i < 12; i++)
        {
            _dialogs.SavePath = Path.Combine(_tempDir, $"deck{i}.pptx");
            vm.SaveAsCommand.Execute(null);
        }
        _dialogs.SavePath = Path.Combine(_tempDir, "deck5.pptx");
        vm.SaveAsCommand.Execute(null);

        Assert.Equal(AppSettings.MaxRecentFiles, vm.RecentFiles.Count);
        Assert.EndsWith("deck5.pptx", vm.RecentFiles[0]);
        Assert.Single(vm.RecentFiles, p => p.EndsWith("deck5.pptx"));
        Assert.DoesNotContain(vm.RecentFiles, p => p.EndsWith("deck0.pptx"));
        Assert.Equal(vm.RecentFiles, new SettingsService(settingsPath).Settings.RecentFiles);
    }

    /// <summary>Opening from Recent loads that file.</summary>
    [Fact]
    public void OpenRecent_LoadsFile()
    {
        var path = Path.Combine(_tempDir, "recent.pptx");
        var vm = NewViewModel();
        vm.AddSlideCommand.Execute(null);
        _dialogs.SavePath = path;
        vm.SaveCommand.Execute(null);
        vm.NewCommand.Execute(null);

        vm.OpenRecentCommand.Execute(path);

        Assert.Empty(_dialogs.Errors);
        Assert.Equal(2, vm.Slides.Count);
    }

    // ── Slideshow and notes ──────────────────────────────────────────

    /// <summary>From Beginning starts at slide 1; From Current Slide starts at the selected slide.</summary>
    [Fact]
    public void Slideshow_FromBeginningAndFromCurrent()
    {
        var vm = NewViewModel();
        vm.AddSlideCommand.Execute(null);
        vm.AddSlideCommand.Execute(null);
        var starts = new List<int>();
        vm.SlideshowRequested += starts.Add;

        vm.StartSlideshowCommand.Execute(null);
        vm.StartSlideshowFromCurrentCommand.Execute(null);

        Assert.Equal(new[] { 0, 2 }, starts);
    }

    /// <summary>Typing notes marks the deck changed; the notes pane can be toggled.</summary>
    [Fact]
    public void Notes_EditMarksDirty_PaneToggles()
    {
        var vm = NewViewModel();
        Assert.False(vm.IsDirty);

        vm.CurrentSlide!.Notes = "Speak slowly";
        Assert.True(vm.IsDirty);
        Assert.Equal("Speak slowly", vm.Presentation.Slides[0].Notes);

        Assert.True(vm.IsNotesPaneVisible);
        vm.ToggleNotesPaneCommand.Execute(null);
        Assert.False(vm.IsNotesPaneVisible);
    }
}
