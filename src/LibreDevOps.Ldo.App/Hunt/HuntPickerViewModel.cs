using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>A hunt that can be opened: from the library, or a query from earlier in the session.</summary>
/// <param name="Name">Its name, or the query's first line for one from earlier.</param>
/// <param name="FromText">Where it comes from, in words.</param>
/// <param name="Purpose">What it looks for, or empty.</param>
/// <param name="Query">The KQL.</param>
/// <param name="IsEarlier">Whether it is a query from earlier in the session.</param>
/// <param name="Window">How far back it looks, or looked when it ran.</param>
public sealed record HuntChoice(string Name, string FromText, string Purpose, string Query, bool IsEarlier, HuntWindow Window = HuntWindow.LastMonth)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Whether every word typed is in its name, where it comes from, what it is for or its query, case ignored.</summary>
    /// <param name="filter">The words typed.</param>
    /// <returns>Whether it matches.</returns>
    public bool Matches(string filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return filter.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).All(word =>
            Name.Contains(word, StringComparison.OrdinalIgnoreCase)
            || FromText.Contains(word, StringComparison.OrdinalIgnoreCase)
            || Purpose.Contains(word, StringComparison.OrdinalIgnoreCase)
            || Query.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Choosing a hunt to open in the editor: typed words narrow the list, the arrow keys move, and
/// Enter or a click opens the one chosen.
/// </summary>
public sealed partial class HuntPickerViewModel : ObservableObject
{
    private readonly Action<HuntChoice> open;

    /// <summary>Makes the picker.</summary>
    /// <param name="choices">The hunts, in the order shown.</param>
    /// <param name="problem">What was wrong with the settings file's hunts, or empty.</param>
    /// <param name="open">Opens the one chosen.</param>
    public HuntPickerViewModel(IReadOnlyList<HuntChoice> choices, string problem, Action<HuntChoice> open)
    {
        Choices = choices;
        Problem = problem;
        this.open = open;
        Narrow();
    }

    /// <summary>Every hunt offered.</summary>
    public IReadOnlyList<HuntChoice> Choices { get; }

    /// <summary>What was wrong with the settings file's hunts, or empty.</summary>
    public string Problem { get; }

    /// <summary>Whether the settings file's hunts could not be read.</summary>
    public bool HasProblem => Problem.Length > 0;

    /// <summary>The hunts holding every word typed.</summary>
    public ObservableCollection<HuntChoice> Matches { get; } = [];

    /// <summary>The words typed.</summary>
    [ObservableProperty]
    public partial string Filter { get; set; } = string.Empty;

    /// <summary>The hunt Enter opens.</summary>
    [ObservableProperty]
    public partial HuntChoice? Selected { get; set; }

    /// <summary>Why nothing is listed, or empty when something is.</summary>
    [ObservableProperty]
    public partial string NoneText { get; private set; } = string.Empty;

    partial void OnFilterChanged(string value) => Narrow();

    [RelayCommand]
    private void MoveDown() => Move(1);

    [RelayCommand]
    private void MoveUp() => Move(-1);

    [RelayCommand]
    private void Open(HuntChoice? choice)
    {
        if ((choice ?? Selected) is { } chosen)
        {
            open(chosen);
        }
    }

    private void Narrow()
    {
        Matches.Clear();
        foreach (HuntChoice choice in Choices.Where(choice => choice.Matches(Filter)))
        {
            Matches.Add(choice);
        }

        NoneText = Matches.Count > 0 ? string.Empty : Choices.Count == 0 ? Words.AppTexts.HuntPickNone.Format() : Words.AppTexts.HuntPickNoMatch.Format();
        if (Selected is null || !Matches.Contains(Selected))
        {
            Selected = Matches.FirstOrDefault();
        }
    }

    private void Move(int by)
    {
        if (Matches.Count == 0)
        {
            return;
        }

        int at = Selected is null ? -1 : Matches.IndexOf(Selected);
        Selected = Matches[Math.Clamp(at + by, 0, Matches.Count - 1)];
    }
}
