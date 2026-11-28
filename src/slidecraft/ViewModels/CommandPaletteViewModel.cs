using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using slidecraft.Services;

namespace slidecraft.ViewModels;

/// <summary>One runnable entry in the title-bar search (command palette).</summary>
/// <param name="LabelKey">Resource key of the command's label, e.g. <c>"Cmd_Save"</c>.</param>
/// <param name="Command">Command to run.</param>
/// <param name="Parameter">Optional command parameter.</param>
public sealed record PaletteEntry(string LabelKey, ICommand Command, object? Parameter = null)
{
    /// <summary>The label in the current UI language.</summary>
    public string Label => LocalizationService.Instance.Get(LabelKey);

    /// <summary>Whether the command can run right now.</summary>
    public bool CanRun => Command.CanExecute(Parameter);
}

/// <summary>
/// The title-bar "Search" box: filters every implemented ribbon command by
/// its label and runs the chosen one.
/// </summary>
public sealed partial class CommandPaletteViewModel : ObservableObject
{
    /// <summary>Maximum number of matches shown.</summary>
    public const int MaxResults = 12;

    private readonly List<PaletteEntry> _entries = new();

    /// <summary>All registered commands.</summary>
    public IReadOnlyList<PaletteEntry> Entries => _entries;

    /// <summary>Commands matching <see cref="Query"/>.</summary>
    public ObservableCollection<PaletteEntry> Results { get; } = new();

    /// <summary>Text typed into the search box.</summary>
    [ObservableProperty] private string _query = "";

    /// <summary>The highlighted result (run on Enter).</summary>
    [ObservableProperty] private PaletteEntry? _selectedResult;

    /// <summary>Whether the result list is shown.</summary>
    public bool IsOpen => Query.Trim().Length > 0;

    /// <summary>Whether a non-empty query matched nothing.</summary>
    public bool HasNoResults => IsOpen && Results.Count == 0;

    /// <summary>Register a command so it can be found by label.</summary>
    public void Register(string labelKey, ICommand command, object? parameter = null) =>
        _entries.Add(new PaletteEntry(labelKey, command, parameter));

    partial void OnQueryChanged(string value) => Refresh();

    /// <summary>
    /// Recompute <see cref="Results"/>. A command matches when every word of
    /// the query occurs in its localized label or in its resource key (so
    /// English words such as "save" also work while the UI is in Kannada).
    /// Labels that start with the query rank first.
    /// </summary>
    public void Refresh()
    {
        Results.Clear();
        var words = Query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0)
        {
            var q = Query.Trim();
            var matches = _entries
                .Where(e => words.All(w => Matches(e, w)))
                .OrderByDescending(e => e.Label.StartsWith(q, StringComparison.CurrentCultureIgnoreCase))
                .ThenBy(e => e.Label, StringComparer.CurrentCultureIgnoreCase)
                .Take(MaxResults);
            foreach (var m in matches) Results.Add(m);
        }
        SelectedResult = Results.FirstOrDefault();
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(HasNoResults));
    }

    private static bool Matches(PaletteEntry e, string word) =>
        e.Label.Contains(word, StringComparison.CurrentCultureIgnoreCase)
        || e.LabelKey.Contains(word, StringComparison.OrdinalIgnoreCase);

    /// <summary>Run <paramref name="entry"/> (or the selected result) if it can run, then clear the search.</summary>
    [RelayCommand]
    private void Run(PaletteEntry? entry)
    {
        entry ??= SelectedResult;
        if (entry is null || !entry.CanRun) return;
        Query = "";
        entry.Command.Execute(entry.Parameter);
    }

    /// <summary>Clear the search box and close the list.</summary>
    [RelayCommand]
    private void Clear() => Query = "";
}
