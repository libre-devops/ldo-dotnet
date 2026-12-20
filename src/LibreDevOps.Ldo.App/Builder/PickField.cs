using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step's setting picked from what the profile has, never typed: the choices are those the app
/// offers itself, then the list as read. A value already kept that the list doesn't hold, as in a
/// runbook made on another profile, stays, marked, until another is picked.
/// </summary>
public sealed partial class PickField : ObservableObject
{
    private readonly IReadOnlyList<PickOption> offered;
    private readonly Func<PickOption, bool> isCurrent;
    private readonly Func<string?> current;
    private readonly Action<PickOption> choose;
    private readonly PickWords words;

    // The value held when the list doesn't hold it, shown as the choice.
    private PickOption? kept;

    /// <summary>Makes the field.</summary>
    /// <param name="automationId">What UI Automation finds it by.</param>
    /// <param name="label">What it is, as its label says, for a screen reader.</param>
    /// <param name="offered">What the app offers before the list, such as Defender XDR before the workspaces.</param>
    /// <param name="isCurrent">Whether a choice is the value the step holds.</param>
    /// <param name="current">The value the step holds, as it is shown; null or empty when it holds none.</param>
    /// <param name="choose">Takes a choice into the step.</param>
    /// <param name="words">What it says of its list.</param>
    public PickField(string automationId, string label, IReadOnlyList<PickOption> offered, Func<PickOption, bool> isCurrent, Func<string?> current, Action<PickOption> choose, PickWords words)
    {
        AutomationId = automationId;
        Label = label;
        this.offered = offered ?? throw new ArgumentNullException(nameof(offered));
        this.isCurrent = isCurrent ?? throw new ArgumentNullException(nameof(isCurrent));
        this.current = current ?? throw new ArgumentNullException(nameof(current));
        this.choose = choose ?? throw new ArgumentNullException(nameof(choose));
        this.words = words ?? throw new ArgumentNullException(nameof(words));
        Choices = Listed();
    }

    /// <summary>What UI Automation finds it by.</summary>
    public string AutomationId { get; }

    /// <summary>What it is, as its label says.</summary>
    public string Label { get; }

    /// <summary>The list it picks from; its first read starts when it is given.</summary>
    public PickList? List
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            if (field is not null)
            {
                field.Read -= OnRead;
                field.PropertyChanged -= OnListChanged;
            }

            field = value;
            if (value is not null)
            {
                value.Read += OnRead;
                value.PropertyChanged += OnListChanged;
                _ = value.WantAsync();
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasList));
            OnPropertyChanged(nameof(CanRefresh));
            Refresh();
        }
    }

    /// <summary>Whether it has a list to pick from.</summary>
    public bool HasList => List is not null;

    /// <summary>Whether its list can be read again: one read from a service, not one the app knows.</summary>
    public bool CanRefresh => List is { IsKnown: false };

    /// <summary>What can be picked: what the app offers, the list, then the value held if the list lacks it.</summary>
    public IReadOnlyList<PickOption> Choices { get; private set; }

    /// <summary>The choice that is the value held; picking one takes it into the step.</summary>
    public PickOption? Chosen
    {
        get => Choices.FirstOrDefault(choice => !ReferenceEquals(choice, kept) && isCurrent(choice)) ?? kept;
        set
        {
            // A list put in place of another clears the box's choice: that is not the person's.
            if (value is not null && !Equals(value, Chosen))
            {
                choose(value);
                Refresh();
            }
        }
    }

    /// <summary>What to say under the field: no list, loading, couldn't load, or nothing in it.</summary>
    public string StatusText =>
        List is null ? words.NoList.Format()
        : List.StatusText.Length > 0 ? List.StatusText
        : List.IsRead && List.Options.Count == 0 ? words.Empty.Format()
        : string.Empty;

    /// <summary>Whether there is anything to say under the field.</summary>
    public bool HasStatus => StatusText.Length > 0;

    /// <summary>Lists the choices again, as when the value held changed.</summary>
    public void Refresh()
    {
        Choices = Listed();
        OnPropertyChanged(nameof(Choices));
        OnPropertyChanged(nameof(Chosen));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(HasStatus));
    }

    private List<PickOption> Listed()
    {
        List<PickOption> all = [.. offered, .. List?.Options ?? []];
        kept = !all.Any(isCurrent) && current() is { Length: > 0 } held
            ? new PickOption(held, held, List?.IsRead == true ? words.Missing.Format() : string.Empty)
            : null;
        if (kept is not null)
        {
            all.Add(kept);
        }

        return all;
    }

    private void OnRead(object? sender, EventArgs e) => Refresh();

    private void OnListChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(HasStatus));
    }
}
