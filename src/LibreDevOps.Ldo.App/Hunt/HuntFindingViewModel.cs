using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>One finding of the KQL checks, as the list under the editor shows it.</summary>
/// <param name="finding">The finding.</param>
public sealed class HuntFindingViewModel(KqlFinding finding)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Message;

    /// <summary>The check's id.</summary>
    public string Code { get; } = finding.Code;

    /// <summary>Where the finding is: its line and column.</summary>
    public string Position { get; } = AppTexts.HuntPosition.Format(new TextValue("line", finding.Line), new TextValue("column", finding.Column));

    /// <summary>What is wrong.</summary>
    public string Message { get; } = finding.What.ToString();

    /// <summary>Where in the query's text the finding starts, counted from zero.</summary>
    public int Start { get; } = finding.Start;

    /// <summary>How many characters the finding covers.</summary>
    public int Length { get; } = finding.Length;

    /// <summary>Whether the query cannot run as it stands.</summary>
    public bool IsError { get; } = finding.Severity == KqlSeverity.Error;
}
