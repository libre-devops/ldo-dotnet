using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>Which of the triage form's choices a chip is one of.</summary>
public enum TriageGroup
{
    /// <summary>Who owns the incidents.</summary>
    Owner,

    /// <summary>Their status.</summary>
    Status,

    /// <summary>What they were.</summary>
    Classification,

    /// <summary>The determination under the classification.</summary>
    Determination,
}

/// <summary>One chip in a row of choices on the triage form: its value as Graph writes it, null to leave it.</summary>
public sealed partial class TriageChoice : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>Makes the choice.</summary>
    /// <param name="group">The row it is in.</param>
    /// <param name="value">Its value, or null for "leave as it is".</param>
    /// <param name="text">What it says.</param>
    public TriageChoice(TriageGroup group, string? value, string text)
    {
        Group = group;
        Value = value;
        Text = text;
    }

    /// <summary>The row it is in.</summary>
    public TriageGroup Group { get; }

    /// <summary>Its value, or null for "leave as it is".</summary>
    public string? Value { get; }

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it is the one chosen in its row.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}
