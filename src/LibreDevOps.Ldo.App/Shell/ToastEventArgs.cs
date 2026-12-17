namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A small note for the corner of the window: never the only copy of what it says.</summary>
public sealed class ToastEventArgs : EventArgs
{
    /// <summary>Makes a note.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="isFailure">Whether it tells of something that failed, which stays until it is closed.</param>
    /// <param name="stays">Whether it waits to be closed though nothing failed, as one asking the person to do something does.</param>
    public ToastEventArgs(string text, bool isFailure = false, bool stays = false)
    {
        Text = text;
        IsFailure = isFailure;
        Stays = stays || isFailure;
    }

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it tells of something that failed.</summary>
    public bool IsFailure { get; }

    /// <summary>Whether it waits to be closed: one that tells of a failure, or asks something of the person.</summary>
    public bool Stays { get; }
}
