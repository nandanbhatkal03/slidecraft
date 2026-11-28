using System.Reflection;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>One keyboard shortcut for Help &gt; Keyboard Shortcuts.</summary>
/// <param name="Keys">Key combination, e.g. "Ctrl+S" (key names are not translated).</param>
/// <param name="DescriptionKey">Resource key of what the shortcut does.</param>
public sealed record KeyboardShortcut(string Keys, string DescriptionKey)
{
    /// <summary>What the shortcut does, in the current UI language.</summary>
    public string Description => LocalizationService.Instance.Get(DescriptionKey);
}

/// <summary>A third-party library listed in Help &gt; About.</summary>
/// <param name="Name">Package name (a proper noun, not translated).</param>
/// <param name="Version">Version used.</param>
/// <param name="Licence">Licence name.</param>
/// <param name="PurposeKey">Resource key of what the library is used for.</param>
public sealed record LibraryInfo(string Name, string Version, string Licence, string PurposeKey)
{
    /// <summary>What the library is used for, in the current UI language.</summary>
    public string Purpose => LocalizationService.Instance.Get(PurposeKey);
}

/// <summary>Static content of the Help tab's dialogs.</summary>
public static class HelpContent
{
    /// <summary>Every keyboard shortcut the editor supports, in display order.</summary>
    public static IReadOnlyList<KeyboardShortcut> Shortcuts { get; } = new[]
    {
        new KeyboardShortcut("Ctrl+N", "Cmd_New"),
        new KeyboardShortcut("Ctrl+O", "Cmd_Open"),
        new KeyboardShortcut("Ctrl+S", "Cmd_Save"),
        new KeyboardShortcut("Ctrl+Shift+S", "Cmd_SaveAs"),
        new KeyboardShortcut("Ctrl+M", "Cmd_NewSlide"),
        new KeyboardShortcut("Ctrl+Z", "Cmd_Undo"),
        new KeyboardShortcut("Ctrl+Y", "Cmd_Redo"),
        new KeyboardShortcut("Ctrl+X", "Cmd_Cut"),
        new KeyboardShortcut("Ctrl+C", "Cmd_Copy"),
        new KeyboardShortcut("Ctrl+V", "Cmd_Paste"),
        new KeyboardShortcut("Ctrl+A", "Cmd_SelectAll"),
        new KeyboardShortcut("Delete", "Cmd_Delete"),
        new KeyboardShortcut("Ctrl+B", "Fmt_Bold"),
        new KeyboardShortcut("Ctrl+I", "Fmt_Italic"),
        new KeyboardShortcut("Ctrl+U", "Fmt_Underline"),
        new KeyboardShortcut("Ctrl+Shift+>", "Fmt_IncreaseFontSize"),
        new KeyboardShortcut("Ctrl+Shift+<", "Fmt_DecreaseFontSize"),
        new KeyboardShortcut("Ctrl+Space", "Fmt_ClearFormatting"),
        new KeyboardShortcut("Ctrl+L", "Para_AlignLeft"),
        new KeyboardShortcut("Ctrl+E", "Para_Center"),
        new KeyboardShortcut("Ctrl+R", "Para_AlignRight"),
        new KeyboardShortcut("Ctrl+J", "Para_Justify"),
        new KeyboardShortcut("Ctrl+F", "Cmd_Find"),
        new KeyboardShortcut("Ctrl+H", "Cmd_Replace"),
        new KeyboardShortcut("Alt+Q", "Search_Placeholder"),
        new KeyboardShortcut("F5", "Cmd_FromBeginning"),
        new KeyboardShortcut("Shift+F5", "Cmd_FromCurrent"),
        new KeyboardShortcut("Esc", "Short_EndShow"),
        new KeyboardShortcut("→ / ← / Space", "Short_ShowNavigate"),
    };

    /// <summary>Libraries shipped with the app and their licences.</summary>
    public static IReadOnlyList<LibraryInfo> Libraries { get; } = new[]
    {
        new LibraryInfo("DocumentFormat.OpenXml", "3.5.1", "MIT", "About_LibOpenXml"),
        new LibraryInfo("Fluent.Ribbon", "11.0.2", "MIT", "About_LibFluent"),
        new LibraryInfo("ControlzEx", "7.0.3", "MIT", "About_LibControlzEx"),
        new LibraryInfo("CommunityToolkit.Mvvm", "8.4.2", "MIT", "About_LibMvvm"),
        new LibraryInfo(".NET 8 / WPF", "8.0", "MIT", "About_LibDotnet"),
    };

    /// <summary>The application version, e.g. "1.0.0".</summary>
    public static string AppVersion =>
        typeof(HelpContent).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? typeof(HelpContent).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
}
