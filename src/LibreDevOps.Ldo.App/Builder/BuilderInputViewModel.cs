using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>Something the runbook being built asks for at Run, as its line in the builder shows it.</summary>
/// <param name="input">What it asks for.</param>
public sealed class BuilderInputViewModel(RunInput input)
{
    /// <summary>What it asks for, as the file writes it.</summary>
    public RunInput Input { get; } = input ?? throw new ArgumentNullException(nameof(input));

    /// <summary>What it is, such as "device: Device" or "ip: IP address, optional".</summary>
    public string Text { get; } = AppTexts.BuilderAskWhat.Format(
        new TextValue("name", input.Name),
        new TextValue("kind", input.Optional
            ? AppTexts.RunsInputOptional.Format(new TextValue("kind", RunInputViewModel.KindName(input.Kind)))
            : RunInputViewModel.KindName(input.Kind)));

    /// <summary>What a screen reader says for its Remove button, naming it.</summary>
    public string RemoveName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderRemove.Format()), new TextValue("item", Text));

    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;
}
