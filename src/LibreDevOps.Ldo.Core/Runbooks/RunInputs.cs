namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// What a runbook asks for when it is run, and what this run was given: set before a run starts,
/// and read by its steps as they run.
/// </summary>
/// <param name="asked">What it asks for, in order.</param>
public sealed class RunInputs(IReadOnlyList<RunInput> asked)
{
    /// <summary>A runbook that asks for nothing.</summary>
    public static RunInputs None => new([]);

    /// <summary>What it asks for, in order.</summary>
    public IReadOnlyList<RunInput> Asked { get; } = asked ?? throw new ArgumentNullException(nameof(asked));

    /// <summary>What this run was given, by name, each checked and made plain; empty text for one optional and not given.</summary>
    public IReadOnlyDictionary<string, string> Values { get; private set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Gives the run its values, as typed: each is checked as its kind says.</summary>
    /// <param name="typed">What was typed, by name.</param>
    /// <exception cref="ArgumentException">A value is not one of its kind, or one that is not optional is missing.</exception>
    public void Give(IReadOnlyDictionary<string, string> typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        Dictionary<string, string> given = new(StringComparer.Ordinal);
        foreach (RunInput input in Asked)
        {
            string? value = input.Check(typed.GetValueOrDefault(input.Name));
            if (value is null && !(input.Optional && string.IsNullOrWhiteSpace(typed.GetValueOrDefault(input.Name))))
            {
                throw new ArgumentException($"{input.Name} is not a {input.Kind}.", nameof(typed));
            }

            given[input.Name] = value ?? string.Empty;
        }

        Values = given;
    }
}
