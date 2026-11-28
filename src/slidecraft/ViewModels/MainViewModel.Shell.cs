using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Models;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// Window-shell state of <see cref="MainViewModel"/>: title bar, status bar
/// text, theme, notes pane, recent files, ribbon option lists and the
/// title-bar command search.
/// </summary>
public partial class MainViewModel
{
    // ── Title bar and status bar ─────────────────────────────────────

    /// <summary>"Presentation1 - Mini PowerPoint", or the file name once saved; "*" marks unsaved changes.</summary>
    public string WindowTitle
    {
        get
        {
            var name = Presentation.FilePath is { } path
                ? Path.GetFileNameWithoutExtension(path)
                : _localization.Get("Doc_DefaultName");
            return $"{name}{(IsDirty ? "*" : "")} - {_localization.Get("AppTitle")}";
        }
    }

    /// <summary>"Slide X of Y" in the current language.</summary>
    public string SlideStatusText
    {
        get
        {
            var index = CurrentSlide is null ? 0 : Slides.IndexOf(CurrentSlide) + 1;
            return string.Format(CultureInfo.CurrentCulture, _localization.Get("Status_SlideOf"), index, Slides.Count);
        }
    }

    /// <summary>Language indicator for the status bar, e.g. "English (United States)".</summary>
    public string LanguageStatusText => _localization.Get("Status_Language");

    // ── Theme ────────────────────────────────────────────────────────

    /// <summary>The chosen theme (System, Light or Dark); persisted in settings.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsThemeSystem), nameof(IsThemeLight), nameof(IsThemeDark))]
    private ThemeMode _themeMode;

    /// <summary>Whether the theme follows Windows (Options radio button).</summary>
    public bool IsThemeSystem => ThemeMode == ThemeMode.System;

    /// <summary>Whether the light theme is forced (Options radio button).</summary>
    public bool IsThemeLight => ThemeMode == ThemeMode.Light;

    /// <summary>Whether the dark theme is forced (Options radio button).</summary>
    public bool IsThemeDark => ThemeMode == ThemeMode.Dark;

    /// <summary>Apply and persist a theme choice.</summary>
    [RelayCommand]
    private void SetTheme(ThemeMode mode)
    {
        ThemeMode = mode;
        _settings.Settings.Theme = mode;
        _settings.Save();
        _theme.Apply(mode);
    }

    // ── Closing and notes ────────────────────────────────────────────

    /// <summary>
    /// Ask whether to save unsaved changes before the window closes.
    /// Returns <c>false</c> when the user cancels (or a save fails), so the window should stay open.
    /// </summary>
    public bool ConfirmClose() => !IsDirty || ConfirmDiscardChanges();

    partial void OnCurrentSlideChanged(SlideViewModel? oldValue, SlideViewModel? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= OnCurrentSlidePropertyChanged;
        if (newValue is not null) newValue.PropertyChanged += OnCurrentSlidePropertyChanged;
        if (SelectedElement is not null && newValue?.Elements.Contains(SelectedElement) != true)
            SelectedElement = null; // selection belongs to the slide that was left
    }

    /// <summary>Typing in the notes pane marks the presentation as changed.</summary>
    private void OnCurrentSlidePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SlideViewModel.Notes)) IsDirty = true;
    }

    // ── Notes pane ───────────────────────────────────────────────────

    /// <summary>Whether the notes pane under the canvas is shown.</summary>
    [ObservableProperty] private bool _isNotesPaneVisible = true;

    /// <summary>Show or hide the notes pane.</summary>
    [RelayCommand]
    private void ToggleNotesPane() => IsNotesPaneVisible = !IsNotesPaneVisible;

    // ── Recent files ─────────────────────────────────────────────────

    /// <summary>Recently opened or saved presentations (newest first, max 10).</summary>
    public ObservableCollection<string> RecentFiles { get; }

    private void AddRecent(string path)
    {
        _settings.AddRecentFile(path);
        RecentFiles.Clear();
        foreach (var p in _settings.Settings.RecentFiles) RecentFiles.Add(p);
    }

    // ── Font size / colour for ribbon binding ────────────────────────

    /// <summary>Whether a text box is selected (enables text formatting controls).</summary>
    public bool HasTextSelection => SelectedElement is { IsText: true };

    /// <summary>
    /// Font size of the selected text box as text for the ribbon combo box.
    /// Setting it applies the size through <see cref="SetFontSizeCommand"/> (undoable).
    /// </summary>
    public string FontSizeText
    {
        get => SelectedElement is { IsText: true } sel ? FormatSize(sel.FontSize) : "";
        set
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var size))
                SetFontSizeCommand.Execute(size);
            OnPropertyChanged();
        }
    }

    /// <summary>Font sizes offered in the font size drop-down.</summary>
    public IReadOnlyList<string> FontSizeChoices { get; } =
        new[] { 8, 9, 10, 10.5, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 40, 44, 48, 54, 60, 66, 72, 80, 88, 96 }
            .Select(s => s.ToString(CultureInfo.InvariantCulture)).ToList();

    /// <summary>Colours in the font colour palette.</summary>
    public ObservableCollection<LocalizedOption<string>> ColorPalette { get; } = new();

    // ── Layouts and transitions ──────────────────────────────────────

    /// <summary>Slide layouts offered by New Slide and Layout.</summary>
    public ObservableCollection<LocalizedOption<string>> LayoutOptions { get; } = new();

    /// <summary>Transitions offered by the Transitions gallery.</summary>
    public ObservableCollection<LocalizedOption<TransitionType>> TransitionOptions { get; } = new();

    /// <summary>The current slide's transition option (two-way for the gallery; setting it is undoable).</summary>
    public LocalizedOption<TransitionType>? CurrentTransition
    {
        get => TransitionOptions.FirstOrDefault(o => o.Value == (CurrentSlide?.Transition ?? TransitionType.None));
        set
        {
            if (value is not null) SetTransitionCommand.Execute(value.Value);
            OnPropertyChanged();
        }
    }

    private void InitializeOptions()
    {
        foreach (var (key, glyph) in new[] { ("Title", "E8A5"), ("TitleContent", "E8FD"), ("Blank", "E7C3") })
            LayoutOptions.Add(new LocalizedOption<string>(key, $"Layout_{key}", glyph));

        foreach (var t in Enum.GetValues<TransitionType>())
            TransitionOptions.Add(new LocalizedOption<TransitionType>(t, $"Trans_{t}", TransitionGlyph(t)));

        foreach (var (name, hex) in new[]
                 {
                     ("Black", "000000"), ("Red", "E74C3C"), ("Blue", "3498DB"), ("Green", "27AE60"),
                     ("Orange", "E67E22"), ("Purple", "9B59B6"), ("Gray", "7F8C8D"), ("White", "FFFFFF")
                 })
            ColorPalette.Add(new LocalizedOption<string>(hex, $"Color_{name}"));
    }

    private static string TransitionGlyph(TransitionType t) => t switch
    {
        TransitionType.Fade => "E7B3",
        TransitionType.Push => "E72A",
        TransitionType.Wipe => "E8C4",
        _ => "E711"
    };

    private void RefreshOptionLabels()
    {
        foreach (var o in LayoutOptions) o.RefreshLabel();
        foreach (var o in TransitionOptions) o.RefreshLabel();
        foreach (var o in ColorPalette) o.RefreshLabel();
    }

    // ── Command search ───────────────────────────────────────────────

    /// <summary>The title-bar search (command palette).</summary>
    public CommandPaletteViewModel Palette { get; } = new();

    /// <summary>Register every working command so the title-bar search can find it.</summary>
    private void RegisterPaletteCommands()
    {
        Palette.Register("Cmd_New", NewCommand);
        Palette.Register("Cmd_Open", OpenCommand);
        Palette.Register("Cmd_Save", SaveCommand);
        Palette.Register("Cmd_SaveAs", SaveAsCommand);
        Palette.Register("Cmd_Undo", UndoCommand);
        Palette.Register("Cmd_Redo", RedoCommand);
        Palette.Register("Cmd_NewSlide", AddSlideCommand, "TitleContent");
        Palette.Register("Cmd_DuplicateSlide", DuplicateSlideCommand);
        Palette.Register("Cmd_DeleteSlide", DeleteSlideCommand);
        Palette.Register("Cmd_MoveUp", MoveSlideUpCommand);
        Palette.Register("Cmd_MoveDown", MoveSlideDownCommand);
        Palette.Register("Cmd_TextBox", AddTextBoxCommand);
        Palette.Register("Cmd_Pictures", AddImageCommand);
        Palette.Register("Fmt_Bold", ToggleBoldCommand);
        Palette.Register("Fmt_Italic", ToggleItalicCommand);
        Palette.Register("Cmd_FromBeginning", StartSlideshowCommand);
        Palette.Register("Cmd_FromCurrent", StartSlideshowFromCurrentCommand);
        Palette.Register("Cmd_Notes", ToggleNotesPaneCommand);
        foreach (var layout in LayoutOptions)
            Palette.Register(layout.LabelKey, ApplyLayoutCommand, layout.Value);
        foreach (var t in TransitionOptions)
            Palette.Register(t.LabelKey, SetTransitionCommand, t.Value);
        Palette.Register("Opt_ThemeLight", SetThemeCommand, ThemeMode.Light);
        Palette.Register("Opt_ThemeDark", SetThemeCommand, ThemeMode.Dark);
        Palette.Register("Opt_ThemeSystem", SetThemeCommand, ThemeMode.System);
    }
}
