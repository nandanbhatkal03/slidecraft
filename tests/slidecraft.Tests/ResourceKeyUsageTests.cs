using System.IO;
using System.Text.RegularExpressions;
using slidecraft.Models;
using Xunit;

namespace slidecraft.Tests;

/// <summary>
/// Guards "every UI string comes from the resource files": every string key
/// the source code refers to must exist in both Strings.en.xaml and
/// Strings.kn.xaml, and the XAML must not contain literal user-visible text.
/// </summary>
public sealed class ResourceKeyUsageTests
{
    /// <summary>Non-string resources and the untranslated language names, which live elsewhere.</summary>
    private static readonly Regex NonStringKey = new(@"^(App\.|AppFontFamily$|SlideFontFamily$|IconFont$|LangName_|Fluent\.|HexToBrush$|BoolToVisibility$)");

    private static string SourceRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var src = Path.Combine(dir.FullName, "src", "slidecraft");
            if (Directory.Exists(src)) return src;
        }
        throw new DirectoryNotFoundException("src/slidecraft not found above the test binaries.");
    }

    private static IEnumerable<string> SourceFiles(string pattern) =>
        Directory.EnumerateFiles(SourceRoot(), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !Path.GetFileName(f).StartsWith("Strings.", StringComparison.Ordinal));

    /// <summary>Keys referenced by XAML (DynamicResource / SetResourceReference) and C# (Get, Register, LabelKey…).</summary>
    private static HashSet<string> ReferencedKeys()
    {
        var keys = new HashSet<string>();
        foreach (var f in SourceFiles("*.xaml"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"DynamicResource\s+([\w.]+)"))
                keys.Add(m.Groups[1].Value);

        var csPatterns = new[]
        {
            @"\.Get\(""(\w+)""\)", @"Register\(""(\w+)""", @"SetResourceReference\([^,]+,\s*""(\w+)""\)",
            @"new KeyboardShortcut\(""[^""]+"",\s*""(\w+)""\)", @"new LibraryInfo\([^)]*""(\w+)""\)",
            @"ShowInfo\(""(\w+)""\)", @"ShowError\(""(\w+)""", @"ShowConfirm\(""(\w+)""\)", @"=> ""(Str_\w+)""",
            @"const string \w*Key = ""(\w+)"""
        };
        foreach (var f in SourceFiles("*.cs"))
        {
            var text = File.ReadAllText(f);
            foreach (var pattern in csPatterns)
                foreach (Match m in Regex.Matches(text, pattern))
                    keys.Add(m.Groups[1].Value);
        }

        // Keys built from values at runtime ($"Layout_{key}", $"Trans_{t}", $"Color_{name}").
        foreach (var layout in new[] { "Title", "TitleContent", "Blank" }) keys.Add($"Layout_{layout}");
        foreach (var t in Enum.GetValues<TransitionType>()) keys.Add($"Trans_{t}");
        foreach (var c in new[] { "Black", "Red", "Blue", "Green", "Orange", "Purple", "Gray", "White" }) keys.Add($"Color_{c}");

        keys.RemoveWhere(k => NonStringKey.IsMatch(k));
        return keys;
    }

    /// <summary>Every key used by the code exists in English and in Kannada.</summary>
    [Fact]
    public void EveryReferencedKey_ExistsInBothLanguages()
    {
        var en = LocalizationTests.LoadKeys("en");
        var kn = LocalizationTests.LoadKeys("kn");
        var used = ReferencedKeys();

        Assert.True(used.Count > 200, $"Scanner found only {used.Count} keys; the patterns may be broken.");
        Assert.Empty(used.Where(k => !en.Contains(k)).OrderBy(k => k));
        Assert.Empty(used.Where(k => !kn.Contains(k)).OrderBy(k => k));
    }

    /// <summary>Every key in the string files is used somewhere (no dead translations).</summary>
    [Fact]
    public void EveryDefinedKey_IsUsed()
    {
        var used = ReferencedKeys();
        Assert.Empty(LocalizationTests.LoadKeys("en").Where(k => !used.Contains(k)).OrderBy(k => k));
    }

    /// <summary>No XAML label, header, tooltip or title is a literal word (numbers, % and symbols are allowed).</summary>
    [Fact]
    public void Xaml_HasNoLiteralUserText()
    {
        var literal = new Regex(@"\b(Content|Header|Text|ToolTip|Title)=""([^""{&]*[A-Za-zಀ-೿][^""]*)""");
        var offenders = SourceFiles("*.xaml")
            .SelectMany(f => literal.Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();
        Assert.Empty(offenders);
    }
}
