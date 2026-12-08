using System.IO.Packaging;
using System.Windows;
using System.Windows.Media;

namespace slidecraft.Helpers;

/// <summary>
/// The single definition of the app's font fallback chains. WPF falls back per
/// character, so a Latin font followed by Kannada fonts shows mixed English /
/// Kannada text correctly.
/// <list type="bullet">
/// <item><see cref="SlideFamily"/> (resource <c>SlideFontFamily</c>): slide text and the inline editor.</item>
/// <item><see cref="UiFamily"/> (resource <c>AppFontFamily</c>): ribbon, panes, dialogs.</item>
/// </list>
/// Kannada uses Nirmala UI (ships with Windows 10/11); the Noto Sans Kannada
/// font bundled in <c>Assets/Fonts</c> (SIL OFL, see <c>LICENSES/</c>) is the
/// last resort, so Kannada still renders if Nirmala UI is missing.
/// </summary>
public static class SlideFonts
{
    /// <summary>Resource key of the slide text font family.</summary>
    public const string SlideResourceKey = "SlideFontFamily";

    /// <summary>Resource key of the UI chrome font family.</summary>
    public const string UiResourceKey = "AppFontFamily";

    /// <summary>Windows' Kannada font, also written to .pptx as the complex-script font.</summary>
    public const string KannadaSystemFont = "Nirmala UI";

    /// <summary>The bundled Noto Sans Kannada, relative to <see cref="BaseUri"/>.</summary>
    public const string BundledKannadaFont = "./Assets/Fonts/#Noto Sans Kannada";

    /// <summary>Fonts appended after any Latin font so Kannada characters always have a glyph.</summary>
    public const string KannadaFallback = KannadaSystemFont + ", " + BundledKannadaFont;

    /// <summary>Default slide text chain: Calibri, then the Kannada fallbacks.</summary>
    public const string SlideFamilySource = "Calibri, " + KannadaFallback;

    /// <summary>
    /// UI chain. WPF names the Windows 11 variable UI font "Segoe UI Variable Text"
    /// (there is no family called just "Segoe UI Variable"); Windows 10 skips it and uses Segoe UI.
    /// </summary>
    public const string UiFamilySource = "Segoe UI Variable Text, Segoe UI, " + KannadaFallback;

    /// <summary>Base URI that resolves <see cref="BundledKannadaFont"/> inside this assembly.</summary>
    public static Uri BaseUri { get; }

    /// <summary>The slide text font family (resource <c>SlideFontFamily</c>).</summary>
    public static FontFamily SlideFamily { get; }

    /// <summary>The UI font family (resource <c>AppFontFamily</c>).</summary>
    public static FontFamily UiFamily { get; }

    /// <summary>Face names that some fonts expose as separate legacy families (e.g. "Calibri Light").</summary>
    private static readonly (string Suffix, FontWeight Weight)[] FaceSuffixes =
    {
        (" Light", FontWeights.Light),
        (" Semilight", FontWeight.FromOpenTypeWeight(350)),
        (" Semibold", FontWeights.SemiBold),
        (" Black", FontWeights.Black)
    };

    private static HashSet<string>? _installed;

    static SlideFonts()
    {
        // pack://application: URIs (the bundled font) are served by a package that WPF's
        // Application type registers in its static constructor; make sure it has run, so
        // the fallback also resolves where no Application exists yet (e.g. unit tests).
        _ = PackUriHelper.UriSchemePack;
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        BaseUri = new Uri("pack://application:,,,/slidecraft;component/");
        SlideFamily = new FontFamily(BaseUri, SlideFamilySource);
        UiFamily = new FontFamily(BaseUri, UiFamilySource);
    }

    /// <summary>
    /// The font family and weight to draw text in <paramref name="font"/>, with the
    /// Kannada fallbacks appended.
    /// </summary>
    /// <remarks>
    /// WPF has no family called "Calibri Light": it resolves the name to the
    /// fixed Light face of Calibri and then ignores Bold and Italic. So when the
    /// name is a face of an installed family, draw with the real family at the
    /// face's weight; Bold and Italic then work, as in PowerPoint.
    /// </remarks>
    public static (FontFamily Family, FontWeight Weight) Resolve(string? font, bool bold)
    {
        var name = string.IsNullOrWhiteSpace(font) ? "Calibri" : font.Trim();
        var weight = FontWeights.Normal;

        if (!IsInstalled(name))
        {
            foreach (var (suffix, faceWeight) in FaceSuffixes)
            {
                if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                var baseName = name[..^suffix.Length];
                if (!IsInstalled(baseName)) continue;
                name = baseName;
                weight = faceWeight;
                break;
            }
        }

        return (new FontFamily(BaseUri, $"{name}, {KannadaFallback}"), bold ? FontWeights.Bold : weight);
    }

    /// <summary>Whether WPF lists <paramref name="family"/> as an installed font family.</summary>
    private static bool IsInstalled(string family)
    {
        _installed ??= new HashSet<string>(
            Fonts.SystemFontFamilies.Select(f => f.Source), StringComparer.OrdinalIgnoreCase);
        return _installed.Contains(family);
    }
}
