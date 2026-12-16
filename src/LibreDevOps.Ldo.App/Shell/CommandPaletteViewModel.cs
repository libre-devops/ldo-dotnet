using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The command palette: every page and every page's command, found by typing. Each word typed must
/// be in an item's name or where it is; names that start with what was typed come first.
/// </summary>
/// <param name="items">Gives what can be done, read each time the palette opens.</param>
/// <param name="run">Does an item chosen.</param>
public sealed partial class CommandPaletteViewModel(Func<IReadOnlyList<PaletteItem>> items, Action<PaletteItem> run) : ObservableObject
{
    private IReadOnlyList<PaletteItem> all = [];

    /// <summary>Whether it is open.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    /// <summary>What has been typed.</summary>
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>The items that match it, best first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMatches), nameof(HasNoMatches), nameof(NoneText))]
    public partial IReadOnlyList<PaletteItem> Matches { get; private set; } = [];

    /// <summary>The item Enter runs.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    public partial PaletteItem? Selected { get; set; }

    /// <summary>Whether anything matches.</summary>
    public bool HasMatches => Matches.Count > 0;

    /// <summary>Whether nothing does, so the palette says so.</summary>
    public bool HasNoMatches => Matches.Count == 0;

    /// <summary>What to say when nothing matches.</summary>
    public string NoneText => AppTexts.PaletteNone.Format(new TextValue("query", Query.Trim()));

    /// <summary>The items that match a search, best first: those whose name starts with it, then the rest in their order.</summary>
    /// <param name="items">Every item.</param>
    /// <param name="query">What was typed.</param>
    /// <returns>The matches.</returns>
    public static IReadOnlyList<PaletteItem> Match(IReadOnlyList<PaletteItem> items, string query)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(query);
        string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string typed = string.Join(' ', words);
        List<PaletteItem> found = [.. items.Where(item => words.All(word => Has(item, word)))];
        return [.. found.Where(item => item.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase)), .. found.Where(item => !item.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase))];
    }

    partial void OnQueryChanged(string value) => Filter();

    [RelayCommand]
    private void Open()
    {
        all = items();
        Query = string.Empty;
        Filter();
        IsOpen = true;
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    private void MoveDown() => Move(1);

    [RelayCommand]
    private void MoveUp() => Move(-1);

    private bool CanRun(PaletteItem? item) => (item ?? Selected) is not null;

    [RelayCommand(CanExecute = nameof(CanRun))]
    private void Run(PaletteItem? item)
    {
        if ((item ?? Selected) is { } chosen)
        {
            IsOpen = false;
            run(chosen);
        }
    }

    private void Filter()
    {
        Matches = Match(all, Query);
        Selected = Matches.Count > 0 ? Matches[0] : null;
    }

    private void Move(int by)
    {
        if (Matches.Count == 0)
        {
            return;
        }

        int at = Selected is null ? -1 : IndexOf(Selected);
        Selected = Matches[Math.Clamp(at + by, 0, Matches.Count - 1)];
    }

    private int IndexOf(PaletteItem item)
    {
        for (int index = 0; index < Matches.Count; index++)
        {
            if (ReferenceEquals(Matches[index], item))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool Has(PaletteItem item, string word) =>
        item.Name.Contains(word, StringComparison.OrdinalIgnoreCase) || item.Detail.Contains(word, StringComparison.OrdinalIgnoreCase);
}
