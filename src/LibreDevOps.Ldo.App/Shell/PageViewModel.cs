using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A page of the app: one entry in the list of pages, and what the main area shows for it.</summary>
/// <param name="id">A short fixed name, such as pim. The window picks the page's icon by it.</param>
/// <param name="name">The page's name in the list of pages.</param>
public abstract partial class PageViewModel(string id, string name) : ObservableObject
{
    /// <summary>A short fixed name, such as pim. The window picks the page's icon by it.</summary>
    public string Id { get; } = id;

    /// <summary>The page's name in the list of pages.</summary>
    public string Name { get; } = name;

    /// <summary>What sort of page it is, which picks its mark in the list of pages: its id, unless several pages are of one sort.</summary>
    public virtual string Kind => Id;

    /// <summary>Where the page sits on the rail: with the day's work unless it says otherwise.</summary>
    public virtual RailPlace Place => RailPlace.Workspace;

    /// <summary>Whether the page is the one on show: the frame says so as the person moves between pages.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; internal set; }

    /// <summary>Raised with a note for the corner of the window: the frame shows it.</summary>
    public event EventHandler<ToastEventArgs>? Toasted;

    /// <summary>The dot beside the page's name in the rail.</summary>
    [ObservableProperty]
    public partial PageMark Mark { get; protected set; }

    /// <summary>What the dot means, in a sentence: shown when the pointer rests on it.</summary>
    [ObservableProperty]
    public partial string MarkText { get; protected set; } = string.Empty;

    /// <summary>Asks the frame to show a note in the corner.</summary>
    /// <param name="note">The note.</param>
    protected void Toast(ToastEventArgs note) => Toasted?.Invoke(this, note);
}
