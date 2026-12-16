using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The profile picker: every profile in the settings file, filtered as the person types, and a
/// switch to the one chosen. The switch can be refused, and the picker then says why.
/// </summary>
public sealed partial class ProfilePickerViewModel : ObservableObject
{
    private readonly Func<string, string?> switchTo;

    /// <summary>Makes the picker.</summary>
    /// <param name="choices">Every profile, in the settings file's order.</param>
    /// <param name="switchTo">Switches the app to the named profile: gives null once it has, or why it would not.</param>
    public ProfilePickerViewModel(IReadOnlyList<ProfileChoice> choices, Func<string, string?> switchTo)
    {
        Choices = choices;
        this.switchTo = switchTo;
        Current = choices.FirstOrDefault(choice => choice.IsCurrent);
        Filter();
    }

    /// <summary>Every profile.</summary>
    public IReadOnlyList<ProfileChoice> Choices { get; }

    /// <summary>The profile the app is open on, if it is one of them.</summary>
    public ProfileChoice? Current { get; }

    /// <summary>The profiles that match what was typed.</summary>
    public ObservableCollection<ProfileChoice> Matches { get; } = [];

    /// <summary>Whether the picker is open.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>What was typed in the filter box.</summary>
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>The profile Enter switches to.</summary>
    [ObservableProperty]
    public partial ProfileChoice? Selected { get; set; }

    /// <summary>Why the last switch was refused, or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRefused))]
    public partial string RefusedText { get; set; } = string.Empty;

    /// <summary>Whether the last switch was refused.</summary>
    public bool IsRefused => RefusedText.Length > 0;

    /// <summary>Whether nothing matches what was typed.</summary>
    [ObservableProperty]
    public partial bool HasNoMatches { get; set; }

    /// <summary>Whether a profile matches every word typed, in its name, description or target.</summary>
    /// <param name="choice">The profile.</param>
    /// <param name="query">What was typed.</param>
    /// <returns>Whether it matches.</returns>
    public static bool Matching(ProfileChoice choice, string query)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(query);
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            choice.Name.Contains(word, StringComparison.OrdinalIgnoreCase)
            || choice.Description.Contains(word, StringComparison.OrdinalIgnoreCase)
            || choice.TargetText.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    partial void OnQueryChanged(string value) => Filter();

    [RelayCommand]
    private void Open()
    {
        (Query, RefusedText) = (string.Empty, string.Empty);
        Filter();
        Selected = Current ?? Matches.FirstOrDefault();
        IsOpen = true;
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    private void MoveDown() => Move(1);

    [RelayCommand]
    private void MoveUp() => Move(-1);

    // The open profile closes the picker; another is switched to, unless the switch is refused.
    [RelayCommand]
    private void Choose(ProfileChoice? choice)
    {
        if ((choice ?? Selected) is not { } chosen)
        {
            return;
        }

        string? refused = chosen.IsCurrent ? null : switchTo(chosen.Name);
        RefusedText = refused ?? string.Empty;
        IsOpen = refused is not null;
    }

    private void Filter()
    {
        Matches.Clear();
        foreach (ProfileChoice choice in Choices.Where(choice => Matching(choice, Query)))
        {
            Matches.Add(choice);
        }

        HasNoMatches = Matches.Count == 0;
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
