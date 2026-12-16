namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// Holds the rail's layout for every frame of the app, keeps each change, and says when it changes,
/// so each profile's rail shows the same.
/// </summary>
/// <param name="start">The layout to start from.</param>
/// <param name="keep">Keeps a layout for next time, saying whether it could; kept for this session only when null.</param>
public sealed class RailLayoutKeeper(RailLayout start, Func<RailLayout, bool>? keep = null)
{
    /// <summary>Raised after the layout changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The layout.</summary>
    public RailLayout Layout { get; private set; } = start;

    /// <summary>Changes the layout, keeps it, and says so.</summary>
    /// <param name="change">The change.</param>
    /// <returns>Whether it was kept for next time. It lasts for this session either way.</returns>
    public bool Change(Func<RailLayout, RailLayout> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        RailLayout changed = change(Layout);
        if (ReferenceEquals(changed, Layout))
        {
            return true;
        }

        Layout = changed;
        bool kept = keep?.Invoke(changed) ?? true;
        Changed?.Invoke(this, EventArgs.Empty);
        return kept;
    }
}
