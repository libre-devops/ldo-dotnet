using System.Text;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// What each step waits for, from the order the person put them in, so the builder never asks:
/// a step waits for the sign-in or role before it, so the checks after one run side by side; a
/// manual check waits for nothing, since it sends nothing, so the person makes it while the rest
/// run; an HTTP request waits for nothing either, since it signs in to its own API; and a Jira
/// record waits for every check before it, a manual check among them. And the ids a new runbook
/// or step is given.
/// </summary>
public static class StepOrder
{
    private const int Longest = 64;

    /// <summary>The steps each step waits for, in the order of the steps.</summary>
    /// <param name="steps">The steps, in order.</param>
    /// <returns>For each step, the ids it waits for.</returns>
    public static IReadOnlyList<IReadOnlyList<string>> After(IReadOnlyList<BuilderStepViewModel> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        List<IReadOnlyList<string>> after = [];
        List<string> checks = [];
        string? gate = null;
        foreach (BuilderStepViewModel step in steps)
        {
            if (step.IsRecord)
            {
                after.Add([.. checks]);
            }
            else
            {
                after.Add(gate is null || step.Kind is "sign-in" or "manual" or "http" ? [] : [gate]);
            }

            if (step.IsGate)
            {
                gate = step.Id;
            }

            if (step.IsCheck)
            {
                checks.Add(step.Id);
            }
        }

        return after;
    }

    /// <summary>An id made from a name: lower-case letters, digits and hyphens, and none already taken.</summary>
    /// <param name="name">The name, or a kind.</param>
    /// <param name="taken">The ids taken.</param>
    /// <param name="otherwise">The id when the name has no letters or digits.</param>
    /// <returns>The id.</returns>
    public static string IdFor(string name, IEnumerable<string> taken, string otherwise = "my-runbook")
    {
        HashSet<string> used = new(taken ?? [], StringComparer.Ordinal);
        string stem = Slug(name ?? string.Empty) is { Length: > 0 } slug ? slug : otherwise;
        string id = stem;
        for (int number = 2; used.Contains(id); number++)
        {
            string tail = $"-{number}";
            id = stem[..Math.Min(stem.Length, Longest - tail.Length)].TrimEnd('-') + tail;
        }

        return id;
    }

    // Letters and digits kept, lower-cased, anything else a single hyphen, none at either end.
    private static string Slug(string name)
    {
        StringBuilder slug = new(name.Length);
        foreach (char letter in name.Trim())
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                slug.Append(char.ToLowerInvariant(letter));
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        string id = slug.ToString().Trim('-');
        return id.Length > Longest ? id[..Longest].TrimEnd('-') : id;
    }
}
