using System.Security.Cryptography;
using System.Text;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The team runbook one of the person's own runbooks was copied from: its id, its name, and a hash
/// of it as it was read then, so the copy can say when the team's has changed since. Kept in the
/// person's own file alone: never in the code the builder shows, nor in a file it exports.
/// </summary>
/// <param name="Id">The team runbook's id.</param>
/// <param name="Name">Its name then, said once it is no longer among the team's runbooks.</param>
/// <param name="Hash">Its hash then (<see cref="HashOf" />).</param>
public sealed record CopiedFrom(string Id, string Name, string Hash)
{
    /// <summary>A link to a team runbook as it is read now.</summary>
    /// <param name="team">The team runbook.</param>
    /// <returns>The link.</returns>
    public static CopiedFrom Of(RunbookSettings team)
    {
        ArgumentNullException.ThrowIfNull(team);
        return new CopiedFrom(team.Id, team.Name, HashOf(team));
    }

    /// <summary>
    /// A hash of what a runbook does when it runs: SHA-256, as 64 lower-case hex digits, of the
    /// runbook as the app writes it (<see cref="RunbookJson" />), with the words that only label it
    /// left out: its name and description, and each step's name and description. So a file laid
    /// out another way, with keys in another order, a default written or not, or a label reworded,
    /// hashes the same; any change to what it asks for at Run, its steps, their order and what each
    /// waits for, or anything a step reads, checks or sends, hashes otherwise.
    /// </summary>
    /// <param name="runbook">The runbook.</param>
    /// <returns>The hash.</returns>
    public static string HashOf(RunbookSettings runbook)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        RunbookSettings bare = runbook with
        {
            Name = string.Empty,
            Purpose = null,
            Steps = [.. runbook.Steps.Select(step => step with { Basics = step.Basics with { Name = null, Purpose = null } })],
            CopiedFrom = null,
        };

        // The writer ends its lines as the system does: hashed the same on any.
        string written = RunbookJson.Write([bare]).ReplaceLineEndings("\n");
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(written)));
    }
}
