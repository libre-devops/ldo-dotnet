namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// One limit a service sets on how often it may be asked: so many requests in so long, to the paths
/// it covers. A request goes only when every limit covering it has room.
/// </summary>
public sealed class PaceRule
{
    /// <summary>Makes a limit.</summary>
    /// <param name="name">What it limits, in words, such as advanced hunting.</param>
    /// <param name="count">How many requests it allows in the time.</param>
    /// <param name="per">The time.</param>
    /// <param name="paths">Parts of a path it covers, any of them, without regard to case; none covers every path.</param>
    /// <param name="eachOperation">Whether each operation (each path template) has its own count, as on an API whose every operation has its own limit. Otherwise every request it covers shares one.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count or the time is not above zero.</exception>
    public PaceRule(string name, int count, TimeSpan per, IReadOnlyList<string>? paths = null, bool eachOperation = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(per, TimeSpan.Zero);
        Name = name;
        Count = count;
        Per = per;
        Paths = paths ?? [];
        EachOperation = eachOperation;
    }

    /// <summary>What it limits, in words.</summary>
    public string Name { get; }

    /// <summary>How many requests it allows in the time.</summary>
    public int Count { get; }

    /// <summary>The time.</summary>
    public TimeSpan Per { get; }

    /// <summary>Parts of a path it covers; none covers every path.</summary>
    public IReadOnlyList<string> Paths { get; }

    /// <summary>Whether each operation has its own count.</summary>
    public bool EachOperation { get; }

    /// <summary>Whether it covers a path.</summary>
    /// <param name="path">The path, as sent.</param>
    /// <returns>Whether it covers it.</returns>
    public bool Covers(string path) => Paths.Count == 0 || Paths.Any(part => path.Contains(part, StringComparison.OrdinalIgnoreCase));
}

/// <summary>How a service is paced: how many requests may be out to it at once, and the limits it sets.</summary>
public sealed class Pace
{
    /// <summary>Makes a pace.</summary>
    /// <param name="atOnce">How many requests may be out at once.</param>
    /// <param name="rules">The limits the service sets.</param>
    /// <exception cref="ArgumentOutOfRangeException">Fewer than one at once.</exception>
    public Pace(int atOnce, IReadOnlyList<PaceRule> rules)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(atOnce);
        ArgumentNullException.ThrowIfNull(rules);
        AtOnce = atOnce;
        Rules = rules;
    }

    /// <summary>The pace of a service that publishes no limits of its own: four requests out at once.</summary>
    public static Pace Default { get; } = new(4, []);

    /// <summary>How many requests may be out at once.</summary>
    public int AtOnce { get; }

    /// <summary>The limits the service sets.</summary>
    public IReadOnlyList<PaceRule> Rules { get; }
}
