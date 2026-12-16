namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A small note for the corner of the window: never the only copy of what it says.</summary>
public sealed class ToastEventArgs : EventArgs
{
    /// <summary>Makes a note.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="isFailure">Whether it tells of something that failed, which stays until it is closed.</param>
    public ToastEventArgs(string text, bool isFailure = false)
    {
        Text = text;
        IsFailure = isFailure;
    }

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it tells of something that failed.</summary>
    public bool IsFailure { get; }
}
