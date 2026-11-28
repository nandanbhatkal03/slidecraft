using System.IO;
using System.Xml.Linq;
using slidecraft.Helpers;
using slidecraft.Services;
using Xunit;

namespace slidecraft.Tests;

/// <summary>
/// Localization tests per §9.5 of the spec: the English and Kannada string
/// dictionaries must stay in sync, every Kannada value must be translated,
/// and switching language must change what <see cref="LocalizationService.Get"/>
/// returns and persist the choice.
/// </summary>
public sealed class LocalizationTests : IDisposable
{
    private static readonly XNamespace XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>
    /// Keys whose Kannada value may legitimately equal the English one.
    /// Empty today: every UI string has a Kannada translation.
    /// </summary>
    private static readonly HashSet<string> AllowedIdentical = new();

    private readonly string _tempDir;

    /// <summary>Create a temporary directory for the persisted-language file.</summary>
    public LocalizationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "slidecraft_loc_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>Clean up temporary files.</summary>
    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private LocalizationService NewService() => new(Path.Combine(_tempDir, "language.txt"));

    /// <summary>Parse a Strings.*.xaml file (copied next to the test assembly) into key → value.</summary>
    private static Dictionary<string, string> LoadStrings(string code)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Resources", $"Strings.{code}.xaml");
        var doc = XDocument.Load(path);
        return doc.Root!.Elements()
            .ToDictionary(e => (string)e.Attribute(XamlNs + "Key")!, e => e.Value);
    }

    /// <summary>All keys defined in a string file (used by other test classes).</summary>
    internal static HashSet<string> LoadKeys(string code) => LoadStrings(code).Keys.ToHashSet();

    // ── Dictionary parity ────────────────────────────────────────────

    /// <summary>Every English key exists in Kannada and vice versa.</summary>
    [Fact]
    public void StringFiles_HaveIdenticalKeySets()
    {
        var en = LoadStrings("en").Keys.ToHashSet();
        var kn = LoadStrings("kn").Keys.ToHashSet();

        Assert.Empty(en.Except(kn)); // keys missing from Kannada
        Assert.Empty(kn.Except(en)); // keys missing from English
    }

    /// <summary>No Kannada value is empty or a copy of its English value.</summary>
    [Fact]
    public void KannadaValues_AreNonEmptyAndTranslated()
    {
        var en = LoadStrings("en");
        var kn = LoadStrings("kn");

        var empty = kn.Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key);
        var untranslated = kn
            .Where(p => !AllowedIdentical.Contains(p.Key) && en.TryGetValue(p.Key, out var e) && e == p.Value)
            .Select(p => p.Key);

        Assert.Empty(empty);
        Assert.Empty(untranslated);
    }

    /// <summary>Format placeholders ({0}, {1}) match so string.Format never throws.</summary>
    [Fact]
    public void FormatPlaceholders_MatchBetweenLanguages()
    {
        var en = LoadStrings("en");
        var kn = LoadStrings("kn");

        foreach (var (key, enValue) in en)
        {
            var enArgs = Placeholders(enValue);
            Assert.True(enArgs.SetEquals(Placeholders(kn[key])), $"Placeholder mismatch for '{key}'.");
        }
    }

    private static HashSet<string> Placeholders(string s) =>
        System.Text.RegularExpressions.Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).ToHashSet();

    // ── LocalizationService behaviour ────────────────────────────────

    /// <summary>SetLanguage("kn") then Get("Cmd_Save") returns ಉಳಿಸಿ.</summary>
    [Fact]
    public void SetLanguage_Kannada_GetReturnsKannadaString()
    {
        var loc = NewService();

        loc.SetLanguage("kn");

        Assert.Equal("kn", loc.CurrentCulture);
        Assert.Equal("ಉಳಿಸಿ", loc.Get("Cmd_Save"));
    }

    /// <summary>Switching back to English restores English strings.</summary>
    [Fact]
    public void SetLanguage_BackToEnglish_GetReturnsEnglishString()
    {
        var loc = NewService();

        loc.SetLanguage("kn");
        loc.SetLanguage("en");

        Assert.Equal("Save", loc.Get("Cmd_Save"));
    }

    /// <summary>ToggleLanguage flips between the two languages and raises LanguageChanged.</summary>
    [Fact]
    public void ToggleLanguage_SwitchesAndRaisesEvent()
    {
        var loc = NewService();
        loc.SetLanguage("en");
        int raised = 0;
        loc.LanguageChanged += () => raised++;

        loc.ToggleLanguage();

        Assert.Equal("kn", loc.CurrentCulture);
        Assert.Equal("en", loc.OtherLanguage);
        Assert.Equal(1, raised);
    }

    /// <summary>The chosen language is persisted and read back by a new instance (next run).</summary>
    [Fact]
    public void SetLanguage_PersistsChoiceAcrossInstances()
    {
        NewService().SetLanguage("kn");

        Assert.Equal("kn", NewService().LoadPersistedLanguage());
    }

    /// <summary>With no saved file, or a corrupt one, the default is English.</summary>
    [Fact]
    public void LoadPersistedLanguage_MissingOrInvalid_DefaultsToEnglish()
    {
        Assert.Equal("en", NewService().LoadPersistedLanguage());

        File.WriteAllText(Path.Combine(_tempDir, "language.txt"), "fr");
        Assert.Equal("en", NewService().LoadPersistedLanguage());
    }

    /// <summary>Unknown language codes are rejected.</summary>
    [Fact]
    public void SetLanguage_UnsupportedCode_Throws()
    {
        Assert.Throws<ArgumentException>(() => NewService().SetLanguage("fr"));
    }

    /// <summary>A missing key falls back to the key itself.</summary>
    [Fact]
    public void Get_MissingKey_ReturnsKey()
    {
        var loc = NewService();
        loc.SetLanguage("en");

        Assert.Equal("No_Such_Key", loc.Get("No_Such_Key"));
    }

    // ── Kannada detection helpers ────────────────────────────────────

    /// <summary>ContainsKannada detects the U+0C80–U+0CFF block only.</summary>
    [Theory]
    [InlineData("ನಮಸ್ಕಾರ", true)]
    [InlineData("Hello ನಮಸ್ಕಾರ", true)]
    [InlineData("Hello", false)]
    [InlineData("नमस्ते", false)] // Devanagari, not Kannada
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ContainsKannada_DetectsKannadaBlock(string? text, bool expected)
    {
        Assert.Equal(expected, LocalizationService.ContainsKannada(text));
    }

    /// <summary>Mixed text splits into script runs; neutral characters stay with their neighbours.</summary>
    [Fact]
    public void ScriptSegmenter_SplitsMixedTextByScript()
    {
        var segments = ScriptSegmenter.Split("Hello ನಮಸ್ಕಾರ, ಜಗತ್ತು! World");

        Assert.Equal(
            new[] { new ScriptSegment("Hello ", false), new ScriptSegment("ನಮಸ್ಕಾರ, ಜಗತ್ತು! ", true), new ScriptSegment("World", false) },
            segments);
        Assert.Equal("Hello ನಮಸ್ಕಾರ, ಜಗತ್ತು! World", string.Concat(segments.Select(s => s.Text)));
    }

    /// <summary>Empty input yields a single empty segment so an empty line still exports a run.</summary>
    [Fact]
    public void ScriptSegmenter_EmptyText_YieldsOneEmptySegment()
    {
        Assert.Equal(new[] { new ScriptSegment("", false) }, ScriptSegmenter.Split(""));
    }
}
