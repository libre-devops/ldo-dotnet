using System.Windows.Input;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A small note for the corner of the window: never the only copy of what it says.</summary>
public sealed class ToastEventArgs : EventArgs
{
    /// <summary>Makes a note.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="isFailure">Whether it tells of something that failed, which stays until it is closed.</param>
    /// <param name="stays">Whether it waits to be closed though nothing failed, as one asking the person to do something does.</param>
    /// <param name="opens">The id of the page it is about, which its Open button shows; null when it is about none.</param>
    /// <param name="undo">Undoes what it tells of, for its Undo button, while it can; null when it has none. The page offers it too.</param>
    public ToastEventArgs(string text, bool isFailure = false, bool stays = false, string? opens = null, ICommand? undo = null)
    {
        Text = text;
        IsFailure = isFailure;
        Stays = stays || isFailure;
        Opens = opens;
        Undo = undo;
    }

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it tells of something that failed.</summary>
    public bool IsFailure { get; }

    /// <summary>Whether it waits to be closed: one that tells of a failure, or asks something of the person.</summary>
    public bool Stays { get; }

    /// <summary>The id of the page it is about, which its Open button shows; null when it is about none.</summary>
    public string? Opens { get; }

    /// <summary>Undoes what it tells of, for its Undo button; null when it has none.</summary>
    public ICommand? Undo { get; }
}
