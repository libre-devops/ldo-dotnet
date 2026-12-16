namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Holds the look as last kept, so that a change to one part of it (the zoom, the theme) keeps
/// the rest as it was. Each change is written to the file at once.
/// </summary>
public sealed class LookKeeper
{
    private readonly string path;
    private readonly Lock gate = new();
    private Look look;

    /// <summary>Reads the look kept in a file.</summary>
    /// <param name="path">The file.</param>
    public LookKeeper(string path)
    {
        this.path = path ?? throw new ArgumentNullException(nameof(path));
        look = LookFile.Read(path);
    }

    /// <summary>The look as it is now.</summary>
    public Look Current
    {
        get
        {
            lock (gate)
            {
                return look;
            }
        }
    }

    /// <summary>Changes the look and keeps it.</summary>
    /// <param name="change">What it becomes, from what it was.</param>
    /// <returns>Whether it was kept.</returns>
    public bool Change(Func<Look, Look> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (gate)
        {
            look = change(look);
            return LookFile.Keep(path, look);
        }
    }
}
