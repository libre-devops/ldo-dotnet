using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step's setting picked from what the profile has, never typed: the choices are those the app
/// offers itself, then the list as read. A value already kept that the list doesn't hold, as in a
/// runbook made on another profile, stays, marked, until another is picked. It is marked only when
/// somebody has looked: the list was read in full, and the runbook runs on the profile it was read
/// from.
/// </summary>
public sealed partial class PickField : ObservableObject
{
    private readonly Func<PickOption, bool> isCurrent;
    private readonly Func<string?> current;
    private readonly Action<PickOption> choose;

    // What the app offers before the list.
    private IReadOnlyList<PickOption> offered;

    private PickWords words;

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

    /// <summary>Raised when its list has been read, or it is given one read already: the step looks at what it holds against it.</summary>
    public event EventHandler? ListRead;

    /// <summary>What UI Automation finds it by.</summary>
    public string AutomationId { get; }

    /// <summary>What it is, as its label says.</summary>
    public string Label { get; }

    /// <summary>What a screen reader says for its Refresh button, naming the list: a card may hold two.</summary>
    public string RefreshName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderPickRefresh.Format()), new TextValue("item", Label));

    /// <summary>What its box says while nothing is picked, such as "Select a role".</summary>
    public string Prompt => Words.Prompt.Format();

    /// <summary>Whether nothing is picked, so the box shows its prompt.</summary>
    public bool ShowsPrompt => Chosen is null;

    /// <summary>What it says of its list; changed when what it has no list for changes, as without a Jira site.</summary>
    public PickWords Words
    {
        get => words;
        set
        {
            words = value ?? throw new ArgumentNullException(nameof(value));
            Refresh();
        }
    }

    /// <summary>
    /// Whether, while the step holds nothing, it takes the list's one entry when the list has just
    /// the one: for a step just added, never for one read from a runbook, whose values are its own.
    /// </summary>
    public bool TakesTheOnlyOne { get; set; }

    /// <summary>
    /// What to say under it when the runbook runs on another profile than the one its list is read
    /// from; empty when it runs on this one. Nothing it holds is then said to be missing, and
    /// nothing is taken for it: the list is not the runbook's own.
    /// </summary>
    public string Elsewhere
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!string.Equals(field, value, StringComparison.Ordinal))
            {
                field = value;
                Refresh();
            }
        }
    } = string.Empty;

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

            // A list read before it was given says nothing more: what it holds is looked at now.
            // One read from here on says so itself, even when its read ends at once.
            bool read = value is { IsRead: true };
            if (value is not null)
            {
                value.Read += OnRead;
                value.PropertyChanged += OnListChanged;
                _ = value.WantAsync();
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasList));
            OnPropertyChanged(nameof(CanRefresh));
            if (read)
            {
                Arrived();
            }
            else
            {
                Refresh();
            }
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

    /// <summary>Whether the step holds a value that its list, read in full for the profile the runbook runs on, doesn't have.</summary>
    public bool IsMissing => kept is not null && Looked;

    /// <summary>What to say of a value held that the list doesn't have; empty when it has it, or nobody has looked.</summary>
    public string MissingText => IsMissing ? Words.Missing.Format() : string.Empty;

    /// <summary>What to say under the field: no list, loading, couldn't load, or nothing in it; then that the list is another profile's.</summary>
    public string StatusText
    {
        get
        {
            if (List is null)
            {
                return Words.NoList.Format();
            }

            string said = List.StatusText.Length > 0 ? List.StatusText
                : List.IsRead && List.Options.Count == 0 ? Words.Empty.Format()
                : string.Empty;
            return string.Join(' ', new[] { said, Elsewhere }.Where(part => part.Length > 0));
        }
    }

    /// <summary>Whether there is anything to say under the field.</summary>
    public bool HasStatus => StatusText.Length > 0;

    // Whether anybody has looked for what it holds: the list was read, all of it, for the runbook's own profile.
    private bool Looked => List is { IsRead: true, IsWhole: true } && Elsewhere.Length == 0;

    /// <summary>Changes what the app offers before the list, as when the profile's own workspace becomes known.</summary>
    /// <param name="choices">What the app offers, in order.</param>
    public void Offer(IReadOnlyList<PickOption> choices)
    {
        offered = choices ?? throw new ArgumentNullException(nameof(choices));
        Refresh();
    }

    /// <summary>Lists the choices again, as when the value held changed.</summary>
    public void Refresh()
    {
        Choices = Listed();
        OnPropertyChanged(nameof(Choices));
        OnPropertyChanged(nameof(Chosen));
        OnPropertyChanged(nameof(ShowsPrompt));
        OnPropertyChanged(nameof(Prompt));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(HasStatus));
        OnPropertyChanged(nameof(IsMissing));
        OnPropertyChanged(nameof(MissingText));
    }

    private List<PickOption> Listed()
    {
        List<PickOption> all = [.. offered, .. List?.Options ?? []];
        kept = !all.Any(isCurrent) && current() is { Length: > 0 } held
            ? new PickOption(held, held, Looked ? Words.Missing.Format() : string.Empty)
            : null;
        if (kept is not null)
        {
            all.Add(kept);
        }

        return all;
    }

    // The list is read: a step just added that holds nothing takes its one entry, as a person would have to.
    private void Arrived()
    {
        if (TakesTheOnlyOne && Looked && offered.Count == 0 && string.IsNullOrEmpty(current()) && List is { Options: [PickOption only] })
        {
            choose(only);
        }

        Refresh();
        ListRead?.Invoke(this, EventArgs.Empty);
    }

    private void OnRead(object? sender, EventArgs e) => Arrived();

    private void OnListChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(HasStatus));
    }
}
