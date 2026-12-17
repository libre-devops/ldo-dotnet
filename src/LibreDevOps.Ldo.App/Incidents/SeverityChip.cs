using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>A chip that shows or hides the incidents of one severity, with how many there are.</summary>
public sealed partial class SeverityChip : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Makes the chip, shown.</summary>
    /// <param name="severity">The severity as Graph writes it.</param>
    public SeverityChip(string severity)
    {
        Severity = severity;
        Name = IncidentWords.Severity(severity);
        Text = Name;
    }

    /// <summary>The severity as Graph writes it.</summary>
    public string Severity { get; }

    /// <summary>The severity's name.</summary>
    public string Name { get; }

    /// <summary>Whether its incidents are shown.</summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; } = true;

    /// <summary>Its words: the name and how many.</summary>
    [ObservableProperty]
    public partial string Text { get; private set; }

    /// <summary>How many incidents read are of the severity.</summary>
    [ObservableProperty]
    public partial int Count { get; private set; }

    /// <summary>Says how many there are.</summary>
    /// <param name="count">How many.</param>
    public void Counted(int count)
    {
        Count = count;
        Text = $"{Name} {count}";
    }
}
