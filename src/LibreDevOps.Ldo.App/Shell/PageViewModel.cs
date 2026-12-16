using CommunityToolkit.Mvvm.ComponentModel;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A page of the app: one entry in the list of pages, and what the main area shows for it.</summary>
/// <param name="id">A short fixed name, such as pim. The window picks the page's icon by it.</param>
/// <param name="name">The page's name in the list of pages.</param>
public abstract class PageViewModel(string id, string name) : ObservableObject
{
    /// <summary>A short fixed name, such as pim. The window picks the page's icon by it.</summary>
    public string Id { get; } = id;

    /// <summary>The page's name in the list of pages.</summary>
    public string Name { get; } = name;

    /// <summary>What sort of page it is, which picks its mark in the list of pages: its id, unless several pages are of one sort.</summary>
    public virtual string Kind => Id;
}
