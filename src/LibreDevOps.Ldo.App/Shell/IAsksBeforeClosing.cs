namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A page that holds work not saved, which asks the person before the window closes.</summary>
public interface IAsksBeforeClosing
{
    /// <summary>
    /// Asked as the window closes, or Windows ends the session. With nothing to lose it says so at
    /// once. With work not saved it asks Save, Don't save or Cancel, in its own way, and the window
    /// waits: once the person has saved or let the work go, the page calls <paramref name="close" />;
    /// on Cancel the window stays open.
    /// </summary>
    /// <param name="close">Closes the window, called once the person has said it may close.</param>
    /// <returns>Whether it is asking, so the window must not close yet.</returns>
    bool AsksBeforeClosing(Action close);
}
