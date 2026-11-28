using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>
/// Find and Replace across every text box on every slide (Home &gt; Editing).
/// Find Next walks forward from the current slide and selects the text box
/// that contains the next match; Replace All is a single undo step.
/// </summary>
public sealed partial class FindReplaceViewModel : ObservableObject
{
    private readonly MainViewModel _owner;

    // Position of the last match: slide index, element index, character index.
    private (int Slide, int Element, int Char)? _last;

    /// <summary>Creates the find/replace state for <paramref name="owner"/>.</summary>
    public FindReplaceViewModel(MainViewModel owner) => _owner = owner;

    /// <summary>Text to look for.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FindNextCommand), nameof(ReplaceCommand), nameof(ReplaceAllCommand))]
    private string _findText = "";

    /// <summary>Replacement text.</summary>
    [ObservableProperty] private string _replaceText = "";

    /// <summary>Whether upper/lower case must match.</summary>
    [ObservableProperty] private bool _matchCase;

    /// <summary>Result of the last action, in the current UI language (empty before any search).</summary>
    [ObservableProperty] private string _statusText = "";

    private StringComparison Comparison =>
        MatchCase ? StringComparison.Ordinal : StringComparison.CurrentCultureIgnoreCase;

    private bool HasFindText => FindText.Length > 0;

    partial void OnFindTextChanged(string value) => _last = null;

    partial void OnMatchCaseChanged(bool value) => _last = null;

    /// <summary>Select the next text box containing <see cref="FindText"/>, wrapping around the deck.</summary>
    [RelayCommand(CanExecute = nameof(HasFindText))]
    private void FindNext()
    {
        var match = Search(After());
        if (match is null)
        {
            StatusText = LocalizationService.Instance.Get("Find_NotFound");
            return;
        }
        _last = match;
        _owner.SelectSearchResult(match.Value.Slide, match.Value.Element);
        StatusText = "";
    }

    /// <summary>Replace the current match (if any) and move to the next one.</summary>
    [RelayCommand(CanExecute = nameof(HasFindText))]
    private void Replace()
    {
        if (_last is { } m && TextAt(m.Slide, m.Element) is { } text
            && m.Char + FindText.Length <= text.Length
            && string.Compare(text, m.Char, FindText, 0, FindText.Length, Comparison) == 0)
        {
            _owner.PushUndoSnapshot();
            SetText(m.Slide, m.Element, text.Remove(m.Char, FindText.Length).Insert(m.Char, ReplaceText));
            _last = (m.Slide, m.Element, m.Char + ReplaceText.Length - 1);
            _owner.MarkChanged();
        }
        FindNext();
    }

    /// <summary>Replace every match in the deck as one undoable change.</summary>
    [RelayCommand(CanExecute = nameof(HasFindText))]
    private void ReplaceAll()
    {
        int count = 0;
        var slides = _owner.Slides;
        for (int s = 0; s < slides.Count; s++)
        {
            for (int e = 0; e < slides[s].Elements.Count; e++)
            {
                if (TextAt(s, e) is not { } text) continue;
                int n = CountOccurrences(text);
                if (n == 0) continue;
                if (count == 0) _owner.PushUndoSnapshot();
                SetText(s, e, ReplaceOccurrences(text));
                count += n;
            }
        }
        if (count > 0) _owner.MarkChanged();
        _last = null;
        StatusText = string.Format(CultureInfo.CurrentCulture,
            LocalizationService.Instance.Get("Find_ReplacedCount"), count);
    }

    // ── Search helpers ───────────────────────────────────────────────

    /// <summary>Where the next search starts: just after the last match, or at the current slide.</summary>
    private (int Slide, int Element, int Char) After()
    {
        if (_last is { } m) return (m.Slide, m.Element, m.Char + 1);
        var current = _owner.CurrentSlide is { } cs ? Math.Max(0, _owner.Slides.IndexOf(cs)) : 0;
        return (current, 0, 0);
    }

    /// <summary>Find the first match at or after <paramref name="start"/>, wrapping once around the deck.</summary>
    private (int Slide, int Element, int Char)? Search((int Slide, int Element, int Char) start)
    {
        var slides = _owner.Slides;
        for (int pass = 0; pass <= slides.Count; pass++)
        {
            int s = (start.Slide + pass) % Math.Max(1, slides.Count);
            if (s >= slides.Count) break;
            int firstElement = pass == 0 ? start.Element : 0;
            for (int e = firstElement; e < slides[s].Elements.Count; e++)
            {
                if (TextAt(s, e) is not { } text) continue;
                int from = pass == 0 && e == start.Element ? start.Char : 0;
                if (from > text.Length) continue;
                int at = text.IndexOf(FindText, from, Comparison);
                if (at >= 0) return (s, e, at);
            }
        }
        return null; // the last pass revisits the starting slide from its beginning (wrap-around)
    }

    private string? TextAt(int slide, int element)
    {
        var slides = _owner.Slides;
        if (slide < 0 || slide >= slides.Count || element < 0 || element >= slides[slide].Elements.Count) return null;
        var el = slides[slide].Elements[element];
        return el.IsText && !el.IsEmptyPlaceholder ? el.Text : null;
    }

    private void SetText(int slide, int element, string text) => _owner.Slides[slide].Elements[element].Text = text;

    private int CountOccurrences(string text)
    {
        int count = 0, at = 0;
        while ((at = text.IndexOf(FindText, at, Comparison)) >= 0)
        {
            count++;
            at += FindText.Length;
        }
        return count;
    }

    private string ReplaceOccurrences(string text) =>
        MatchCase ? text.Replace(FindText, ReplaceText, StringComparison.Ordinal)
                  : text.Replace(FindText, ReplaceText, StringComparison.CurrentCultureIgnoreCase);
}
