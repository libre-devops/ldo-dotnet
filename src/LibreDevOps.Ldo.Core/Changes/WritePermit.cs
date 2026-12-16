namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>Leave to send one change, once. Only the code that carries out a confirmed plan makes them.</summary>
public sealed class WritePermit
{
    private int used;

    internal WritePermit(string key, int position)
    {
        Key = key;
        Position = position;
    }

    /// <summary>The key of the change in its plan.</summary>
    public string Key { get; }

    /// <summary>Where the change comes in its plan, counted from one.</summary>
    public int Position { get; }

    /// <summary>Spends the permit.</summary>
    /// <exception cref="InvalidOperationException">It was spent before: a change is sent once.</exception>
    internal void Use()
    {
        if (Interlocked.Exchange(ref used, 1) == 1)
        {
            throw new InvalidOperationException($"The permit for {Key} has been used: a change is sent once.");
        }
    }
}
