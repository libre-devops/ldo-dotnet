using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>A column of an earlier step's table that a hunt being built is given, as a list it calls by name.</summary>
/// <param name="use">The column, the step and the name.</param>
public sealed partial class HuntUseViewModel(HuntUse use) : ObservableObject
{
    /// <summary>The column, the step and the name, as the file writes them.</summary>
    public HuntUse Use { get; } = use;

    /// <summary>What it is, such as alerts_Device: the Device column of 2. Check alerts.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveName))]
    public partial string Text { get; private set; } = CloudTexts.HuntingUsesWhat.Format(new TextValue("name", use.Name), new TextValue("column", use.Column), new TextValue("step", use.Step));

    /// <summary>What a screen reader says for its Remove button, naming it.</summary>
    public string RemoveName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderRemove.Format()), new TextValue("item", Text));

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>Names the step it comes from as the runbook shows it now.</summary>
    /// <param name="step">The step's number and name, or its id when it is no longer before the hunt.</param>
    public void ShowStep(string step) => Text = CloudTexts.HuntingUsesWhat.Format(new TextValue("name", Use.Name), new TextValue("column", Use.Column), new TextValue("step", step));
}
