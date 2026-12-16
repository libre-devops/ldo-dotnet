namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A folder of the person's own runbooks on the rail.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Pages">The ids of the runbooks' pages in it, in order.</param>
public sealed record RailFolder(string Name, IReadOnlyList<string> Pages);

/// <summary>
/// How the person has laid out the rail's runbooks: those pinned to the top, the folders of their
/// own, and the groups closed. Each change gives a new layout.
/// </summary>
/// <param name="Pinned">The ids of the pages pinned to the top, in order.</param>
/// <param name="Folders">The folders, in order.</param>
/// <param name="Closed">The keys of the groups closed: <see cref="TeamKey" />, <see cref="MineKey" />, or a folder's <see cref="FolderKey" />.</param>
public sealed record RailLayout(IReadOnlyList<string> Pinned, IReadOnlyList<RailFolder> Folders, IReadOnlyList<string> Closed)
{
    /// <summary>The key of the team's runbooks' group.</summary>
    public const string TeamKey = "team";

    /// <summary>The key of the person's own runbooks, under the My runbooks page.</summary>
    public const string MineKey = "mine";

    /// <summary>The longest a folder's name may be.</summary>
    public const int LongestName = 40;

    /// <summary>Nothing pinned, no folders, every group open.</summary>
    public static RailLayout Empty { get; } = new([], [], []);

    /// <summary>The key of a folder's group.</summary>
    /// <param name="name">The folder's name.</param>
    /// <returns>Its key.</returns>
    public static string FolderKey(string name) => "folder:" + name;

    /// <summary>Whether a folder's name can be used: 1 to 40 characters once trimmed, none of them a control character.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsGoodName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string trimmed = name.Trim();
        return trimmed.Length is > 0 and <= LongestName && !trimmed.Any(char.IsControl);
    }

    /// <summary>Whether a page is pinned.</summary>
    /// <param name="page">The page's id.</param>
    /// <returns>Whether it is.</returns>
    public bool IsPinned(string page) => Pinned.Contains(page, StringComparer.Ordinal);

    /// <summary>The folder a page is in, or null.</summary>
    /// <param name="page">The page's id.</param>
    /// <returns>The folder's name, or null.</returns>
    public string? FolderOf(string page) => Folders.FirstOrDefault(folder => folder.Pages.Contains(page, StringComparer.Ordinal))?.Name;

    /// <summary>Whether a group is closed.</summary>
    /// <param name="key">The group's key.</param>
    /// <returns>Whether it is.</returns>
    public bool IsClosed(string key) => Closed.Contains(key, StringComparer.Ordinal);

    /// <summary>Whether a folder has a name, whatever its case.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether one has.</returns>
    public bool HasFolder(string name) => Folders.Any(folder => string.Equals(folder.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Pins a page to the top, after those pinned already.</summary>
    /// <param name="page">The page's id.</param>
    /// <returns>The layout with it pinned.</returns>
    public RailLayout Pin(string page) => IsPinned(page) ? this : this with { Pinned = [.. Pinned, page] };

    /// <summary>Unpins a page: it goes back to its place, in its folder if it has one.</summary>
    /// <param name="page">The page's id.</param>
    /// <returns>The layout with it unpinned.</returns>
    public RailLayout Unpin(string page) => this with { Pinned = [.. Pinned.Where(each => each != page)] };

    /// <summary>Moves a page into a folder, made when there is none of that name.</summary>
    /// <param name="page">The page's id.</param>
    /// <param name="folder">The folder's name.</param>
    /// <returns>The layout with it moved.</returns>
    public RailLayout MoveTo(string page, string folder)
    {
        RailLayout without = OutOfFolder(page).AddFolder(folder);
        return without with { Folders = [.. without.Folders.Select(each => each.Name == folder ? each with { Pages = [.. each.Pages, page] } : each)] };
    }

    /// <summary>Takes a page out of its folder.</summary>
    /// <param name="page">The page's id.</param>
    /// <returns>The layout with it loose.</returns>
    public RailLayout OutOfFolder(string page) =>
        this with { Folders = [.. Folders.Select(folder => folder with { Pages = [.. folder.Pages.Where(each => each != page)] })] };

    /// <summary>Adds an empty folder at the end, unless there is one of that name.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The layout with it.</returns>
    public RailLayout AddFolder(string name) => Folders.Any(folder => folder.Name == name) ? this : this with { Folders = [.. Folders, new RailFolder(name, [])] };

    /// <summary>Renames a folder, keeping whether it is closed.</summary>
    /// <param name="from">Its name.</param>
    /// <param name="to">Its new name.</param>
    /// <returns>The layout with it renamed.</returns>
    public RailLayout RenameFolder(string from, string to) => this with
    {
        Folders = [.. Folders.Select(folder => folder.Name == from ? folder with { Name = to } : folder)],
        Closed = [.. Closed.Select(key => key == FolderKey(from) ? FolderKey(to) : key)],
    };

    /// <summary>Deletes a folder: its runbooks stay, loose under My runbooks.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The layout without it.</returns>
    public RailLayout DeleteFolder(string name) => this with
    {
        Folders = [.. Folders.Where(folder => folder.Name != name)],
        Closed = [.. Closed.Where(key => key != FolderKey(name))],
    };

    /// <summary>Opens a closed group, or closes an open one.</summary>
    /// <param name="key">The group's key.</param>
    /// <returns>The layout with it turned over.</returns>
    public RailLayout Toggle(string key) => IsClosed(key) ? Open(key) : this with { Closed = [.. Closed, key] };

    /// <summary>Opens a group.</summary>
    /// <param name="key">The group's key.</param>
    /// <returns>The layout with it open.</returns>
    public RailLayout Open(string key) => IsClosed(key) ? this with { Closed = [.. Closed.Where(each => each != key)] } : this;

    /// <summary>A name for a new folder that no folder has: the name given, then with 2, 3 and on after it.</summary>
    /// <param name="name">The name to start from.</param>
    /// <returns>A free name.</returns>
    public string FreeName(string name)
    {
        string free = name;
        for (int count = 2; HasFolder(free); count++)
        {
            free = $"{name} {count}";
        }

        return free;
    }
}
