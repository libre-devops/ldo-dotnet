using System.Collections.ObjectModel;
using System.Collections.Specialized;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The rail down the side: the day's work, then the runbooks (those pinned, the team's, and the
/// person's own under My runbooks, in their folders), then the app's own pages. Groups open and
/// close, and the page on show is always in sight.
/// </summary>
public sealed class RailViewModel
{
    private readonly IReadOnlyList<PageViewModel> pages;
    private readonly Func<PageViewModel> current;
    private readonly Action<PageViewModel> show;
    private readonly RailLayoutKeeper keeper;
    private readonly Action<ToastEventArgs> toast;

    /// <summary>Makes the rail over a frame's pages.</summary>
    /// <param name="pages">The pages, which may change while the app runs.</param>
    /// <param name="current">Gives the page on show.</param>
    /// <param name="show">Shows a page.</param>
    /// <param name="keeper">The layout, shared by every frame.</param>
    /// <param name="toast">Says something for a moment.</param>
    public RailViewModel(ReadOnlyObservableCollection<PageViewModel> pages, Func<PageViewModel> current, Action<PageViewModel> show, RailLayoutKeeper keeper, Action<ToastEventArgs> toast)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(keeper);
        this.pages = pages;
        this.current = current;
        this.show = show;
        this.keeper = keeper;
        this.toast = toast;
        ((INotifyCollectionChanged)pages).CollectionChanged += (_, _) => Refresh();
        keeper.Changed += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>The rail's lines, as shown: what is inside a closed group is left out.</summary>
    public ObservableCollection<RailEntry> Entries { get; } = [];

    /// <summary>The names of the person's folders.</summary>
    public IReadOnlyList<string> Folders => [.. keeper.Layout.Folders.Select(folder => folder.Name)];

    /// <summary>Marks the page on show, opening whatever it is in so it can be seen.</summary>
    public void OnCurrentChanged()
    {
        PageViewModel page = current();
        if (!Entries.OfType<RailPageEntry>().Any(entry => entry.Page == page))
        {
            RailLayout layout = keeper.Layout;
            string[] around = page.Place switch
            {
                RailPlace.TeamRunbook => [RailLayout.TeamKey],
                RailPlace.OwnRunbook when layout.FolderOf(page.Id) is { } folder => [RailLayout.MineKey, RailLayout.FolderKey(folder)],
                RailPlace.OwnRunbook => [RailLayout.MineKey],
                RailPlace.Workspace or RailPlace.OwnRunbooks or RailPlace.App => [],
                _ => [],
            };
            if (around.Any(layout.IsClosed))
            {
                Keep(keeper.Change(each => around.Aggregate(each, (opened, key) => opened.Open(key))));
                return;
            }
        }

        foreach (RailPageEntry entry in Entries.OfType<RailPageEntry>())
        {
            entry.IsCurrent = entry.Page == page;
        }
    }

    internal void Show(PageViewModel page) => show(page);

    internal void Toggle(string key) => Keep(keeper.Change(layout => layout.Toggle(key)));

    internal void Pin(string page) => Keep(keeper.Change(layout => layout.Pin(page)));

    internal void Unpin(string page) => Keep(keeper.Change(layout => layout.Unpin(page)));

    internal void MoveTo(string page, string folder) => Keep(keeper.Change(layout => layout.MoveTo(page, folder).Open(RailLayout.FolderKey(folder))));

    // Opens the builder on one of the person's own runbooks, asking to delete it if that is what was chosen.
    internal void Edit(string page, bool askDelete)
    {
        if (pages.FirstOrDefault(shown => shown is IEditsRunbooks) is { } builder && ((IEditsRunbooks)builder).Edit(page, askDelete))
        {
            show(builder);
        }
    }

    // Opens the builder on a copy of one of the person's own runbooks, not saved.
    internal void Copy(string page)
    {
        if (pages.FirstOrDefault(shown => shown is IEditsRunbooks) is { } builder && ((IEditsRunbooks)builder).Copy(page))
        {
            show(builder);
        }
    }

    internal void OutOfFolder(string page) => Keep(keeper.Change(layout => layout.OutOfFolder(page)));

    internal void DeleteFolder(string name) => Keep(keeper.Change(layout => layout.DeleteFolder(name)));

    /// <summary>
    /// Whether one of the person's own runbooks, dragged over a line, would go somewhere if dropped
    /// there: into the folder the line is, or is in, or out of its folder onto My runbooks.
    /// </summary>
    /// <param name="target">The line under the pointer.</param>
    /// <param name="page">The runbook's page id.</param>
    /// <returns>Whether dropping it there would move it.</returns>
    public bool CanDrop(RailEntry target, string page) => DropOf(target, page) is not null;

    /// <summary>Moves one of the person's own runbooks as dropping it on a line says; nothing where it cannot go.</summary>
    /// <param name="target">The line it was dropped on.</param>
    /// <param name="page">The runbook's page id.</param>
    public void Drop(RailEntry target, string page)
    {
        if (DropOf(target, page) is { } move)
        {
            Keep(keeper.Change(move));
        }
    }

    // A folder made for the runbook, opened, with its name ready to be typed over.
    internal void NewFolder(string page)
    {
        string name = keeper.Layout.FreeName(AppTexts.RailFolderName.Format());
        MakeFolder(name, layout => layout.MoveTo(page, name));
    }

    // An empty folder, opened, with its name ready to be typed over.
    internal void AddFolder()
    {
        string name = keeper.Layout.FreeName(AppTexts.RailFolderName.Format());
        MakeFolder(name, layout => layout.AddFolder(name));
    }

    private void MakeFolder(string name, Func<RailLayout, RailLayout> make)
    {
        Keep(keeper.Change(layout => make(layout).Open(RailLayout.MineKey).Open(RailLayout.FolderKey(name))));
        Entries.OfType<RailGroupEntry>().FirstOrDefault(group => group.IsFolder && group.Title == name)?.StartRenameCommand.Execute(null);
    }

    // What dropping the runbook on the line would do to the layout, or null where it cannot go.
    private Func<RailLayout, RailLayout>? DropOf(RailEntry target, string page)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!pages.Any(each => each.Id == page && each.Place == RailPlace.OwnRunbook))
        {
            return null;
        }

        string? now = keeper.Layout.FolderOf(page);
        string? into = target switch
        {
            RailGroupEntry { IsFolder: true } folder => folder.Title,
            RailPageEntry { Folder: { } folder } => folder,
            _ => null,
        };
        if (into is not null)
        {
            return string.Equals(into, now, StringComparison.OrdinalIgnoreCase) ? null : layout => layout.MoveTo(page, into).Open(RailLayout.FolderKey(into));
        }

        return target is RailPageEntry { Page.Place: RailPlace.OwnRunbooks } && now is not null ? layout => layout.OutOfFolder(page) : null;
    }

    internal void Rename(string from, string to)
    {
        string name = to.Trim();
        if (name == from)
        {
            return;
        }

        if (!RailLayout.IsGoodName(name))
        {
            toast(new ToastEventArgs(AppTexts.RailFolderBad.Format(), true));
        }
        else if (!string.Equals(name, from, StringComparison.OrdinalIgnoreCase) && keeper.Layout.HasFolder(name))
        {
            toast(new ToastEventArgs(AppTexts.RailFolderTaken.Format(new TextValue("name", name)), true));
        }
        else
        {
            Keep(keeper.Change(layout => layout.RenameFolder(from, name)));
        }
    }

    private void Keep(bool kept)
    {
        if (!kept)
        {
            toast(new ToastEventArgs(AppTexts.RailNotKept.Format(), true));
        }
    }

    private void Refresh()
    {
        RailLayout layout = keeper.Layout;
        List<RailEntry> lines = [];
        Section(lines, AppTexts.RailWorkspace, [.. Placed(RailPlace.Workspace).Select(page => Line(page, 0))]);
        Section(lines, AppTexts.RailRunbooks, Runbooks(layout));
        Section(lines, AppTexts.RailApp, [.. Placed(RailPlace.App).Select(page => Line(page, 0))]);
        Entries.Clear();
        foreach (RailEntry line in lines)
        {
            Entries.Add(line);
        }

        OnCurrentChanged();
    }

    // Pinned first, then the team's, then the person's own under My runbooks: in their folders, then loose.
    private List<RailEntry> Runbooks(RailLayout layout)
    {
        List<PageViewModel> runbooks = [.. pages.Where(page => page.Place is RailPlace.TeamRunbook or RailPlace.OwnRunbook)];
        List<RailEntry> lines = [];
        foreach (PageViewModel pinned in layout.Pinned.Select(id => runbooks.FirstOrDefault(page => page.Id == id)).OfType<PageViewModel>())
        {
            lines.Add(new RailPageEntry(pinned, this, layout.FolderOf(pinned.Id), isPinned: true, isOpen: null) { Depth = 0 });
        }

        List<PageViewModel> team = [.. Placed(RailPlace.TeamRunbook).Where(page => !layout.IsPinned(page.Id))];
        if (team.Count > 0)
        {
            bool open = !layout.IsClosed(RailLayout.TeamKey);
            lines.Add(new RailGroupEntry(RailLayout.TeamKey, AppTexts.RailTeam.Format(), team.Count, open, isFolder: false, this));
            if (open)
            {
                lines.AddRange(team.Select(page => Line(page, 1)));
            }
        }

        lines.AddRange(Mine(layout));
        return lines;
    }

    private List<RailEntry> Mine(RailLayout layout)
    {
        List<PageViewModel> own = [.. Placed(RailPlace.OwnRunbook).Where(page => !layout.IsPinned(page.Id))];
        List<RailEntry> lines = [];
        bool open = !layout.IsClosed(RailLayout.MineKey);
        int depth = 0;
        if (Placed(RailPlace.OwnRunbooks).FirstOrDefault() is { } head)
        {
            lines.Add(new RailPageEntry(head, this, null, isPinned: false, isOpen: open) { Depth = 0 });
            depth = 1;
            if (!open)
            {
                return lines;
            }
        }

        foreach (RailFolder folder in layout.Folders)
        {
            List<PageViewModel> inside = [.. folder.Pages.Select(id => own.FirstOrDefault(page => page.Id == id)).OfType<PageViewModel>()];
            bool folderOpen = !layout.IsClosed(RailLayout.FolderKey(folder.Name));
            lines.Add(new RailGroupEntry(RailLayout.FolderKey(folder.Name), folder.Name, inside.Count, folderOpen, isFolder: true, this) { Depth = depth });
            if (folderOpen)
            {
                lines.AddRange(inside.Select(page => new RailPageEntry(page, this, folder.Name, isPinned: false, isOpen: null) { Depth = depth + 1 }));
            }
        }

        lines.AddRange(own.Where(page => layout.FolderOf(page.Id) is null).Select(page => Line(page, depth)));
        return lines;
    }

    private RailPageEntry Line(PageViewModel page, int depth) => new(page, this, null, isPinned: false, isOpen: null) { Depth = depth };

    private IEnumerable<PageViewModel> Placed(RailPlace place) => pages.Where(page => page.Place == place);

    private static void Section(List<RailEntry> lines, TextEntry title, List<RailEntry> inside)
    {
        if (inside.Count > 0)
        {
            lines.Add(new RailSectionEntry(title.Format()));
            lines.AddRange(inside);
        }
    }
}
