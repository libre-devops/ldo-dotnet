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

    internal void OutOfFolder(string page) => Keep(keeper.Change(layout => layout.OutOfFolder(page)));

    internal void DeleteFolder(string name) => Keep(keeper.Change(layout => layout.DeleteFolder(name)));

    // A folder made for the runbook, opened, with its name ready to be typed over.
    internal void NewFolder(string page)
    {
        string name = keeper.Layout.FreeName(AppTexts.RailFolderName.Format());
        Keep(keeper.Change(layout => layout.MoveTo(page, name).Open(RailLayout.MineKey).Open(RailLayout.FolderKey(name))));
        Entries.OfType<RailGroupEntry>().FirstOrDefault(group => group.IsFolder && group.Title == name)?.StartRenameCommand.Execute(null);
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
        foreach (string id in layout.Pinned)
        {
            if (runbooks.FirstOrDefault(page => page.Id == id) is { } pinned)
            {
                lines.Add(new RailPageEntry(pinned, this, layout.FolderOf(id), isPinned: true, isOpen: null) { Depth = 0 });
            }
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
