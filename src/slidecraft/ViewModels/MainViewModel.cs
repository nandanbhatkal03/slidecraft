using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Helpers;
using slidecraft.Models;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// Main application view model. Owns the presentation model, the observable
/// slide collection, and all commands for file, slide, element and format
/// operations as specified in §7 of the design spec.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IPptxService _pptxService;
    private readonly IDialogService _dialogService;
    private readonly ISettingsService _settings;
    private readonly IThemeService _theme;
    private readonly RelayUndoStack _undoStack = new();
    private readonly LocalizationService _localization = LocalizationService.Instance;

    // ── Observable state ─────────────────────────────────────────────

    /// <summary>The underlying presentation model.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    private PresentationModel _presentation = new();

    /// <summary>Currently selected slide.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SlideStatusText), nameof(CurrentTransition))]
    private SlideViewModel? _currentSlide;

    /// <summary>Currently selected element on the active slide.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FontSizeText), nameof(HasTextSelection))]
    private ElementViewModel? _selectedElement;

    /// <summary>Whether the presentation has unsaved changes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    private bool _isDirty;

    /// <summary>Observable list of slide ViewModels for the thumbnail panel.</summary>
    public ObservableCollection<SlideViewModel> Slides { get; } = new();

    /// <summary>Raised to request the view to re-render the canvas.</summary>
    public event Action? CanvasRefreshRequested;

    /// <summary>Raised to request the view to update the status bar.</summary>
    public event Action? StatusUpdateRequested;

    /// <summary>Raised to request the view to open the slideshow window at the given 0-based slide index.</summary>
    public event Action<int>? SlideshowRequested;

    // ── Constructor ──────────────────────────────────────────────────

    /// <summary>Creates the view model with the real file and dialog services.</summary>
    public MainViewModel(ISettingsService settings, IThemeService theme)
        : this(new PptxService(), new DialogService(), settings, theme) { }

    /// <summary>Creates the view model with the given services (used by tests to simulate the user).</summary>
    /// <param name="pptxService">Reads and writes .pptx files.</param>
    /// <param name="dialogService">Shows file dialogs and message boxes.</param>
    /// <param name="settings">Preferences store; defaults to in-memory settings.</param>
    /// <param name="theme">Theme applier; defaults to one that only records the choice.</param>
    public MainViewModel(IPptxService pptxService, IDialogService dialogService,
                         ISettingsService? settings = null, IThemeService? theme = null)
    {
        _pptxService = pptxService;
        _dialogService = dialogService;
        _settings = settings ?? new SettingsService(null);
        _theme = theme ?? new NullThemeService();
        _themeMode = _settings.Settings.Theme;
        _localization.LanguageChanged += OnLanguageChanged;
        Slides.CollectionChanged += (_, _) => OnPropertyChanged(nameof(SlideStatusText));
        RecentFiles = new ObservableCollection<string>(_settings.Settings.RecentFiles);
        InitializeOptions();
        RegisterPaletteCommands();
        New();
    }

    // ── File commands ────────────────────────────────────────────────

    /// <summary>Create a new presentation with one blank slide.</summary>
    [RelayCommand]
    private void New()
    {
        if (IsDirty && !ConfirmDiscardChanges()) return;

        _undoStack.Clear();
        Presentation = new PresentationModel();
        Slides.Clear();
        SelectedElement = null;

        AddSlideInternal(null); // always start with one blank slide

        IsDirty = false;
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Ask for a .pptx file and open it.</summary>
    [RelayCommand]
    private void Open()
    {
        if (IsDirty && !ConfirmDiscardChanges()) return;

        var path = _dialogService.ShowOpenDialog();
        if (path == null) return;
        OpenFile(path);
    }

    /// <summary>Open a presentation from the Recent list.</summary>
    [RelayCommand]
    private void OpenRecent(string? path)
    {
        if (path is null || (IsDirty && !ConfirmDiscardChanges())) return;
        OpenFile(path);
    }

    /// <summary>Load <paramref name="path"/>, replacing the current deck; shows an error on failure.</summary>
    private void OpenFile(string path)
    {
        try
        {
            var (model, skipped) = _pptxService.Open(path);
            _undoStack.Clear();
            Presentation = model;
            Slides.Clear();
            SelectedElement = null;

            for (int i = 0; i < model.Slides.Count; i++)
                Slides.Add(new SlideViewModel(model.Slides[i], i + 1));

            // Ensure at least one slide
            if (Slides.Count == 0)
                AddSlideInternal(null);

            CurrentSlide = Slides.FirstOrDefault();
            IsDirty = false;

            AddRecent(path);
            if (skipped > 0)
                _dialogService.ShowInfo("Msg_SkippedElements");

            CanvasRefreshRequested?.Invoke();
            StatusUpdateRequested?.Invoke();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Msg_OpenFailed", ex.Message);
        }
    }

    /// <summary>Save the presentation to its current path, or prompt for one.</summary>
    [RelayCommand]
    private void Save()
    {
        if (Presentation.FilePath == null)
        {
            SaveAs();
            return;
        }
        DoSave(Presentation.FilePath);
    }

    /// <summary>Prompt for a path and save the presentation.</summary>
    [RelayCommand]
    private void SaveAs()
    {
        var path = _dialogService.ShowSaveDialog(Presentation.FilePath);
        if (path == null) return;
        DoSave(path);
    }

    /// <summary>Perform the actual save operation.</summary>
    private void DoSave(string path)
    {
        try
        {
            _pptxService.Save(Presentation, path);
            Presentation.FilePath = path;
            IsDirty = false;
            OnPropertyChanged(nameof(WindowTitle));
            AddRecent(path);
            _dialogService.ShowInfo("Msg_SavedOk");
            StatusUpdateRequested?.Invoke();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Msg_SaveFailed", ex.Message);
        }
    }

    // ── Slide commands ───────────────────────────────────────────────

    /// <summary>Add a new slide with an optional layout.</summary>
    [RelayCommand]
    private void AddSlide(string? layoutKey)
    {
        PushUndoSnapshot();
        AddSlideInternal(layoutKey);
        IsDirty = true;
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Internal helper to add a slide without pushing an undo snapshot.</summary>
    private void AddSlideInternal(string? layoutKey)
    {
        var slideModel = new SlideModel();
        LayoutFactory.Apply(slideModel, layoutKey);
        Presentation.Slides.Add(slideModel);

        var vm = new SlideViewModel(slideModel, Slides.Count + 1);
        Slides.Add(vm);
        CurrentSlide = vm;

        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Apply a named layout to the current slide.</summary>
    [RelayCommand]
    public void ApplyLayout(string? layoutKey)
    {
        if (CurrentSlide == null) return;
        PushUndoSnapshot();

        CurrentSlide.Model.Elements.Clear();
        CurrentSlide.Elements.Clear();
        LayoutFactory.Apply(CurrentSlide.Model, layoutKey);

        foreach (var el in CurrentSlide.Model.Elements)
            CurrentSlide.Elements.Add(new ElementViewModel(el));

        SelectedElement = null;
        IsDirty = true;
        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Delete the current slide.</summary>
    [RelayCommand]
    private void DeleteSlide()
    {
        if (CurrentSlide == null || Slides.Count <= 1) return;

        PushUndoSnapshot();
        var idx = Slides.IndexOf(CurrentSlide);
        Presentation.Slides.Remove(CurrentSlide.Model);
        Slides.Remove(CurrentSlide);
        RenumberSlides();

        CurrentSlide = Slides[Math.Min(idx, Slides.Count - 1)];
        IsDirty = true;

        CanvasRefreshRequested?.Invoke();
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Duplicate the current slide.</summary>
    [RelayCommand]
    private void DuplicateSlide()
    {
        if (CurrentSlide == null) return;

        PushUndoSnapshot();
        var srcModel = CurrentSlide.Model;
        var newModel = new SlideModel { Transition = srcModel.Transition };

        foreach (var el in srcModel.Elements)
        {
            switch (el)
            {
                case TextElement t:
                    newModel.Elements.Add(new TextElement
                    {
                        X = t.X, Y = t.Y, Width = t.Width, Height = t.Height,
                        Text = t.Text, FontSize = t.FontSize,
                        Bold = t.Bold, Italic = t.Italic, ColorHex = t.ColorHex
                    });
                    break;
                case ImageElement img:
                    newModel.Elements.Add(new ImageElement
                    {
                        X = img.X, Y = img.Y, Width = img.Width, Height = img.Height,
                        Data = (byte[])img.Data.Clone(), Extension = img.Extension
                    });
                    break;
            }
        }

        var idx = Slides.IndexOf(CurrentSlide) + 1;
        Presentation.Slides.Insert(idx, newModel);
        var vm = new SlideViewModel(newModel, idx + 1);
        Slides.Insert(idx, vm);
        RenumberSlides();

        CurrentSlide = vm;
        IsDirty = true;

        CanvasRefreshRequested?.Invoke();
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Move the current slide up (earlier) in the list.</summary>
    [RelayCommand]
    private void MoveSlideUp()
    {
        if (CurrentSlide == null) return;
        var idx = Slides.IndexOf(CurrentSlide);
        if (idx <= 0) return;

        PushUndoSnapshot();
        Slides.Move(idx, idx - 1);
        (Presentation.Slides[idx], Presentation.Slides[idx - 1]) =
            (Presentation.Slides[idx - 1], Presentation.Slides[idx]);
        RenumberSlides();
        IsDirty = true;
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Move the current slide down (later) in the list.</summary>
    [RelayCommand]
    private void MoveSlideDown()
    {
        if (CurrentSlide == null) return;
        var idx = Slides.IndexOf(CurrentSlide);
        if (idx < 0 || idx >= Slides.Count - 1) return;

        PushUndoSnapshot();
        Slides.Move(idx, idx + 1);
        (Presentation.Slides[idx], Presentation.Slides[idx + 1]) =
            (Presentation.Slides[idx + 1], Presentation.Slides[idx]);
        RenumberSlides();
        IsDirty = true;
        StatusUpdateRequested?.Invoke();
    }

    // ── Element commands ─────────────────────────────────────────────

    /// <summary>Add a text box to the current slide.</summary>
    [RelayCommand]
    private void AddTextBox()
    {
        if (CurrentSlide == null) return;

        PushUndoSnapshot();
        var textEl = new TextElement
        {
            X = 100, Y = 100, Width = 300, Height = 60,
            Text = LocalizationService.Instance.Get("Str_ClickToAddText"),
            FontSize = 24
        };
        var vm = CurrentSlide.AddElement(textEl);
        SelectedElement = vm;
        IsDirty = true;
        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Add an image to the current slide via file dialog.</summary>
    [RelayCommand]
    private void AddImage()
    {
        if (CurrentSlide == null) return;

        var path = _dialogService.ShowImageDialog();
        if (path == null) return;

        try
        {
            var data = File.ReadAllBytes(path);
            var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            if (ext == "jpeg") ext = "jpg";

            // Determine display size: fit within 400 × 300 keeping aspect ratio
            double maxW = 400, maxH = 300;
            using var ms = new MemoryStream(data);
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.StreamSource = ms;
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();

            double w = bmp.PixelWidth;
            double h = bmp.PixelHeight;
            double scale = Math.Min(maxW / w, maxH / h);
            if (scale > 1) scale = 1; // don't upscale
            w *= scale;
            h *= scale;

            PushUndoSnapshot();
            var imgEl = new ImageElement
            {
                X = 100, Y = 100, Width = w, Height = h,
                Data = data, Extension = ext
            };
            var vm = CurrentSlide.AddElement(imgEl);
            SelectedElement = vm;
            IsDirty = true;
            CanvasRefreshRequested?.Invoke();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Msg_OpenFailed", ex.Message);
        }
    }

    /// <summary>Delete the currently selected element.</summary>
    [RelayCommand]
    private void DeleteElement()
    {
        if (CurrentSlide == null || SelectedElement == null) return;
        PushUndoSnapshot();
        CurrentSlide.RemoveElement(SelectedElement);
        SelectedElement = null;
        IsDirty = true;
        CanvasRefreshRequested?.Invoke();
    }

    // ── Format commands ──────────────────────────────────────────────

    /// <summary>Toggle bold on the selected text element.</summary>
    [RelayCommand]
    private void ToggleBold()
    {
        if (SelectedElement is { IsText: true })
        {
            PushUndoSnapshot();
            SelectedElement.Bold = !SelectedElement.Bold;
            IsDirty = true;
            CanvasRefreshRequested?.Invoke();
        }
    }

    /// <summary>Toggle italic on the selected text element.</summary>
    [RelayCommand]
    private void ToggleItalic()
    {
        if (SelectedElement is { IsText: true })
        {
            PushUndoSnapshot();
            SelectedElement.Italic = !SelectedElement.Italic;
            IsDirty = true;
            CanvasRefreshRequested?.Invoke();
        }
    }

    /// <summary>Set the selected text element's font size (6–200 pt); other values are ignored.</summary>
    [RelayCommand]
    private void SetFontSize(double size)
    {
        if (SelectedElement is not { IsText: true } sel) return;
        if (size < MinFontSize || size > MaxFontSize || Math.Abs(sel.FontSize - size) < 0.01) return;
        PushUndoSnapshot();
        sel.FontSize = size;
        IsDirty = true;
        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Set the selected text element's colour from a six-digit RRGGBB hex string.</summary>
    [RelayCommand]
    private void SetColor(string? hex)
    {
        if (SelectedElement is not { IsText: true } sel || hex is null) return;
        if (hex.Equals(sel.ColorHex, StringComparison.OrdinalIgnoreCase)) return;
        PushUndoSnapshot();
        sel.ColorHex = hex.ToUpperInvariant();
        IsDirty = true;
        CanvasRefreshRequested?.Invoke();
    }

    /// <summary>Set the current slide's transition.</summary>
    [RelayCommand]
    private void SetTransition(TransitionType transition)
    {
        if (CurrentSlide == null || CurrentSlide.Transition == transition) return;
        PushUndoSnapshot();
        CurrentSlide.Transition = transition;
        IsDirty = true;
        OnPropertyChanged(nameof(CurrentTransition));
        StatusUpdateRequested?.Invoke();
    }

    /// <summary>Smallest font size accepted by <see cref="SetFontSizeCommand"/>.</summary>
    public const double MinFontSize = 6;

    /// <summary>Largest font size accepted by <see cref="SetFontSizeCommand"/>.</summary>
    public const double MaxFontSize = 200;

    // ── Slideshow ─────────────────────────────────────────────────────

    /// <summary>Start the slideshow from the first slide (F5).</summary>
    [RelayCommand]
    private void StartSlideshow()
    {
        if (Slides.Count == 0) return;
        SlideshowRequested?.Invoke(0);
    }

    /// <summary>Start the slideshow from the current slide (Shift+F5).</summary>
    [RelayCommand]
    private void StartSlideshowFromCurrent()
    {
        if (Slides.Count == 0) return;
        SlideshowRequested?.Invoke(CurrentSlide is null ? 0 : Math.Max(0, Slides.IndexOf(CurrentSlide)));
    }

    // ── Undo / Redo ──────────────────────────────────────────────────

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PreferredObjectCreationHandling = System.Text.Json.Serialization.JsonObjectCreationHandling.Populate
    };

    /// <summary>Create a snapshot of the current presentation model state.</summary>
    public byte[]? CreateSnapshot()
    {
        try
        {
            return JsonSerializer.SerializeToUtf8Bytes(Presentation, _jsonOptions);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Push a snapshot of the current presentation state onto the undo stack.</summary>
    public void PushUndoSnapshot()
    {
        var snapshot = CreateSnapshot();
        if (snapshot != null)
            _undoStack.Push(snapshot);
    }

    /// <summary>Undo the last action by restoring a snapshot.</summary>
    [RelayCommand]
    private void Undo()
    {
        var current = CreateSnapshot();
        if (current == null) return;
        var snapshot = _undoStack.Undo(current);
        if (snapshot == null) return;
        RestoreSnapshot(snapshot);
    }

    /// <summary>Redo the last undone action.</summary>
    [RelayCommand]
    private void Redo()
    {
        var current = CreateSnapshot();
        if (current == null) return;
        var snapshot = _undoStack.Redo(current);
        if (snapshot == null) return;
        RestoreSnapshot(snapshot);
    }

    /// <summary>Restore a JSON snapshot of the presentation model.</summary>
    private void RestoreSnapshot(byte[] snapshot)
    {
        try
        {
            var model = JsonSerializer.Deserialize<PresentationModel>(snapshot, _jsonOptions);
            if (model == null) return;
            Presentation = model;
            Slides.Clear();
            SelectedElement = null;
            for (int i = 0; i < model.Slides.Count; i++)
                Slides.Add(new SlideViewModel(model.Slides[i], i + 1));
            CurrentSlide = Slides.FirstOrDefault();
            IsDirty = true;
            CanvasRefreshRequested?.Invoke();
            StatusUpdateRequested?.Invoke();
        }
        catch { /* restore failures are non-critical */ }
    }

    // ── Language commands ────────────────────────────────────────────

    /// <summary>Code of the active UI language ("en" or "kn").</summary>
    public string CurrentLanguage => _localization.CurrentCulture;

    /// <summary>Whether the UI is currently in English (drives the Language menu check mark).</summary>
    public bool IsEnglish => CurrentLanguage == LocalizationService.English;

    /// <summary>Whether the UI is currently in Kannada (drives the Language menu check mark).</summary>
    public bool IsKannada => CurrentLanguage == LocalizationService.Kannada;

    /// <summary>Switch the UI language to <paramref name="cultureCode"/> ("en" or "kn").</summary>
    [RelayCommand]
    private void SwitchLanguage(string? cultureCode)
    {
        if (cultureCode is null || !LocalizationService.SupportedLanguages.Contains(cultureCode)) return;
        if (cultureCode == CurrentLanguage) return;
        _localization.SetLanguage(cultureCode);
    }

    /// <summary>Toolbar toggle: switch to whichever language is not active.</summary>
    [RelayCommand]
    private void ToggleLanguage() => _localization.ToggleLanguage();

    /// <summary>Refresh language-dependent state after the UI language changes.</summary>
    private void OnLanguageChanged()
    {
        OnPropertyChanged(nameof(CurrentLanguage));
        OnPropertyChanged(nameof(IsEnglish));
        OnPropertyChanged(nameof(IsKannada));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(SlideStatusText));
        OnPropertyChanged(nameof(LanguageStatusText));
        RefreshOptionLabels();
        Palette.Refresh();
        StatusUpdateRequested?.Invoke();
    }

    // ── Helpers ──────────────────────────────────────────────────────

    /// <summary>Re-number all slides after reordering.</summary>
    private void RenumberSlides()
    {
        for (int i = 0; i < Slides.Count; i++)
            Slides[i].SlideNumber = i + 1;
    }

    /// <summary>
    /// Prompt the user to save unsaved changes.
    /// Returns <c>true</c> if it is safe to discard / proceed.
    /// </summary>
    private bool ConfirmDiscardChanges()
    {
        var result = _dialogService.ShowConfirm("Msg_SaveChanges");
        if (result == true)
        {
            Save();
            return !IsDirty; // false if save was cancelled
        }
        return result == false; // No → discard, Cancel → abort
    }
}
