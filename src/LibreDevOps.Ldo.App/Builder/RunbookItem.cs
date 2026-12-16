using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>A runbook in the builder's lists: one of the person's own, or a team's to start from.</summary>
/// <param name="settings">The runbook.</param>
public sealed partial class RunbookItem(RunbookSettings settings) : ObservableObject
{
    /// <summary>The runbook.</summary>
    public RunbookSettings Settings { get; } = settings;

    /// <summary>Its name.</summary>
    public string Name => Settings.Name;

    /// <summary>How many steps it has.</summary>
    public string StepsText => AppTexts.BuilderStepsCount.FormatCount(Settings.Steps.Count);

    /// <summary>The team's copy tip.</summary>
    public string CopyTip => AppTexts.BuilderTeamTip.Format(new TextValue("name", Settings.Name));

    /// <summary>Whether it is the one being edited.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }
}
