using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>One thing worth showing about a step: what it will send, or what came back.</summary>
/// <param name="Label">What the value is, such as role or query.</param>
/// <param name="Value">The value, as text.</param>
/// <param name="IsCode">Whether the value is code (a query), to be shown as such.</param>
public sealed record StepFact(Phrase Label, string Value, bool IsCode = false)
{
    /// <summary>
    /// The page the fact leads to, which the app offers to open in the browser, such as a Jira
    /// issue's: an address the step built from values it checked, or one a service gave it only
    /// once the step has checked that it is on the service's own site, as a table's links are
    /// (<see cref="StepTable.Links"/>). Null for a fact that is only words.
    /// </summary>
    /// <exception cref="ArgumentException">It is not an absolute https address, or it holds a user name or password (<see cref="StepLinks"/>).</exception>
    public Uri? Link
    {
        get;
        init => field = StepLinks.Checked(value, nameof(Link));
    }

    /// <summary>What the link opens, in a word or two, for the button that opens it, such as OPS-123; the value when not given.</summary>
    public string? LinkName { get; init; }
}
