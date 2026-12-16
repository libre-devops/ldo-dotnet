namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>Graph's incident severities and statuses, and their order.</summary>
public static class IncidentSeverities
{
    /// <summary>The severities, most severe first.</summary>
    public static IReadOnlyList<string> Order { get; } = ["high", "medium", "low", "informational"];

    /// <summary>The statuses an incident is still open in: active, in progress, or awaiting action.</summary>
    public static IReadOnlyList<string> Open { get; } = ["active", "inProgress", "awaitingAction"];

    /// <summary>Where a severity comes, most severe first: 0 for high, up to 4 for one not known.</summary>
    /// <param name="severity">Graph's severity, any case.</param>
    /// <returns>Its rank.</returns>
    public static int Rank(string severity)
    {
        for (int rank = 0; rank < Order.Count; rank++)
        {
            if (string.Equals(Order[rank], severity, StringComparison.OrdinalIgnoreCase))
            {
                return rank;
            }
        }

        return Order.Count;
    }

    /// <summary>A severity as Graph writes it: one of <see cref="Order" />, the value given for one not known, or "unknown" for none.</summary>
    /// <param name="severity">Graph's severity, any case.</param>
    /// <returns>The name.</returns>
    public static string Name(string severity)
    {
        int rank = Rank(severity);
        return rank < Order.Count ? Order[rank] : severity is { Length: > 0 } ? severity : "unknown";
    }

    /// <summary>Whether an incident in a status is still open.</summary>
    /// <param name="status">Graph's status.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsOpen(string status) => Open.Contains(status, StringComparer.Ordinal);

    /// <summary>The severities at or above one: medium gives high and medium.</summary>
    /// <param name="minimum">The least severe wanted, any case.</param>
    /// <returns>The severities.</returns>
    /// <exception cref="ArgumentException">It is not a severity.</exception>
    public static IReadOnlyList<string> From(string minimum)
    {
        int rank = Rank(minimum.Trim());
        return rank < Order.Count ? [.. Order.Take(rank + 1)] : throw new ArgumentException($"'{minimum}' is not a severity.", nameof(minimum));
    }
}
