using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Models;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// Home &gt; Font and Home &gt; Paragraph commands of <see cref="MainViewModel"/>.
/// Every command applies to all selected text boxes as one undo step.
/// </summary>
public partial class MainViewModel
{
    /// <summary>Smallest font size accepted by <see cref="SetFontSizeCommand"/>.</summary>
    public const double MinFontSize = 1;

    /// <summary>Largest font size accepted by <see cref="SetFontSizeCommand"/>.</summary>
    public const double MaxFontSize = 400;

    /// <summary>Default size for text boxes that are not layout placeholders (as in PowerPoint).</summary>
    public const double DefaultTextBoxFontSize = TextElement.DefaultFontSize;

    private static readonly double[] FontSizeSteps =
        { 8, 9, 10, 10.5, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 40, 44, 48, 54, 60, 66, 72, 80, 88, 96 };

    private static IReadOnlyList<string>? _fontFamilies;

    /// <summary>Installed font families, sorted by name, for the font name box.</summary>
    public static IReadOnlyList<string> FontFamilies => _fontFamilies ??=
        Fonts.SystemFontFamilies.Select(f => f.Source).Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>The colour applied by the Font Colour button itself (the last one picked from its palette).</summary>
    [ObservableProperty] private string _lastFontColor = "C00000";

    /// <summary>Text boxes the formatting commands act on: all selected text boxes.</summary>
    private List<ElementViewModel> TextTargets() => SelectedElements.Where(e => e.IsText).ToList();

    /// <summary>Apply <paramref name="apply"/> to every target that <paramref name="differs"/>, as one undo step.</summary>
    private void ChangeText(Func<ElementViewModel, bool> differs, Action<ElementViewModel> apply)
    {
        var targets = TextTargets().Where(differs).ToList();
        if (targets.Count == 0) return;
        PushUndoSnapshot();
        foreach (var t in targets) apply(t);
        // No canvas rebuild: each canvas element and thumbnail redraws itself from
        // PropertyChanged, and a rebuild would close an open inline text editor.
        IsDirty = true;
        NotifyFormatState();
    }

    // ── Character formatting ─────────────────────────────────────────

    /// <summary>Toggle bold (Ctrl+B). If the first selected box is bold, all become regular; otherwise all become bold.</summary>
    [RelayCommand]
    private void ToggleBold()
    {
        var on = !(TextTargets().FirstOrDefault()?.Bold ?? true);
        ChangeText(e => e.Bold != on, e => e.Bold = on);
    }

    /// <summary>Toggle italic (Ctrl+I).</summary>
    [RelayCommand]
    private void ToggleItalic()
    {
        var on = !(TextTargets().FirstOrDefault()?.Italic ?? true);
        ChangeText(e => e.Italic != on, e => e.Italic = on);
    }

    /// <summary>Toggle underline (Ctrl+U).</summary>
    [RelayCommand]
    private void ToggleUnderline()
    {
        var on = !(TextTargets().FirstOrDefault()?.Underline ?? true);
        ChangeText(e => e.Underline != on, e => e.Underline = on);
    }

    /// <summary>Toggle strikethrough.</summary>
    [RelayCommand]
    private void ToggleStrikethrough()
    {
        var on = !(TextTargets().FirstOrDefault()?.Strikethrough ?? true);
        ChangeText(e => e.Strikethrough != on, e => e.Strikethrough = on);
    }

    /// <summary>Set the font size (1–400 pt); other values are ignored.</summary>
    [RelayCommand]
    private void SetFontSize(double size)
    {
        if (size < MinFontSize || size > MaxFontSize) return;
        ChangeText(e => Math.Abs(e.FontSize - size) > 0.01, e => e.FontSize = size);
    }

    /// <summary>Increase Font Size: next size in the size list (Ctrl+Shift+&gt;).</summary>
    [RelayCommand]
    private void IncreaseFontSize() =>
        ChangeText(_ => true, e => e.FontSize = Math.Min(MaxFontSize,
            FontSizeSteps.FirstOrDefault(s => s > e.FontSize + 0.01, e.FontSize + 10)));

    /// <summary>Decrease Font Size: previous size in the size list (Ctrl+Shift+&lt;).</summary>
    [RelayCommand]
    private void DecreaseFontSize() =>
        ChangeText(e => e.FontSize > FontSizeSteps[0] + 0.01, e => e.FontSize =
            FontSizeSteps.LastOrDefault(s => s < e.FontSize - 0.01, FontSizeSteps[0]));

    /// <summary>Set the font family by name.</summary>
    [RelayCommand]
    private void SetFontFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        name = name.Trim();
        ChangeText(e => e.FontFamily != name, e => e.FontFamily = name);
    }

    /// <summary>Set the text colour (RRGGBB) and remember it for the Font Colour button.</summary>
    [RelayCommand]
    private void SetColor(string? hex)
    {
        if (hex is null || hex.Length != 6) return;
        hex = hex.ToUpperInvariant();
        LastFontColor = hex;
        ChangeText(e => !string.Equals(e.ColorHex, hex, StringComparison.OrdinalIgnoreCase), e => e.ColorHex = hex);
    }

    /// <summary>The Font Colour button: apply the last colour picked from its palette.</summary>
    [RelayCommand]
    private void ApplyFontColor() => SetColor(LastFontColor);

    /// <summary>Clear All Formatting: remove bold, italic, underline, strikethrough and colour; restore the default font and size.</summary>
    [RelayCommand]
    private void ClearFormatting() => ChangeText(_ => true, e =>
    {
        var template = LayoutFactory.TemplateFor(CurrentSlide?.Model.Layout, e.PlaceholderType);
        e.Bold = e.Italic = e.Underline = e.Strikethrough = false;
        e.ColorHex = "000000";
        e.FontFamily = template?.FontFamily ?? TextElement.DefaultBodyFont;
        e.FontSize = template?.FontSize ?? DefaultTextBoxFontSize;
    });

    // ── Paragraph ────────────────────────────────────────────────────

    /// <summary>Align Left / Center / Right / Justify (Ctrl+L / E / R / J).</summary>
    [RelayCommand]
    private void SetAlignment(TextAlign alignment) =>
        ChangeText(e => e.Alignment != alignment, e => e.Alignment = alignment);

    /// <summary>Whether the selected text is left-aligned (ribbon toggle state).</summary>
    public bool IsAlignLeft => SelectedElement is { IsText: true, Alignment: TextAlign.Left };

    /// <summary>Whether the selected text is centred.</summary>
    public bool IsAlignCenter => SelectedElement is { IsText: true, Alignment: TextAlign.Center };

    /// <summary>Whether the selected text is right-aligned.</summary>
    public bool IsAlignRight => SelectedElement is { IsText: true, Alignment: TextAlign.Right };

    /// <summary>Whether the selected text is justified.</summary>
    public bool IsAlignJustify => SelectedElement is { IsText: true, Alignment: TextAlign.Justify };

    /// <summary>
    /// Font name of the selected text box for the ribbon's font box.
    /// Setting it applies the font through <see cref="SetFontFamilyCommand"/> (undoable).
    /// </summary>
    public string FontFamilyText
    {
        get => SelectedElement is { IsText: true } sel ? sel.FontFamily : "";
        set
        {
            SetFontFamilyCommand.Execute(value);
            OnPropertyChanged();
        }
    }

    /// <summary>Raise change notifications for every property the Font and Paragraph groups bind to.</summary>
    private void NotifyFormatState()
    {
        OnPropertyChanged(nameof(FontSizeText));
        OnPropertyChanged(nameof(FontFamilyText));
        OnPropertyChanged(nameof(HasTextSelection));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(IsAlignLeft));
        OnPropertyChanged(nameof(IsAlignCenter));
        OnPropertyChanged(nameof(IsAlignRight));
        OnPropertyChanged(nameof(IsAlignJustify));
    }

    /// <summary>Text for the font size box (current culture), e.g. "24" or "10.5".</summary>
    private static string FormatSize(double size) => size.ToString("0.#", CultureInfo.CurrentCulture);
}
