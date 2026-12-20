using System.Collections.ObjectModel;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class RailViewModelTests
{
    private readonly ObservableCollection<PageViewModel> pages =
    [
        new Page("incidents", "Incidents", RailPlace.Workspace),
        new Page("hunt", "Hunting", RailPlace.Workspace),
        new Page("runs/team-a", "Team A", RailPlace.TeamRunbook),
        new Page("runs/team-b", "Team B", RailPlace.TeamRunbook),
        new Builder(),
        new Page("runs/mine-a", "Mine A", RailPlace.OwnRunbook),
        new Page("runs/mine-b", "Mine B", RailPlace.OwnRunbook),
        new Page("runs/setup-check", "Setup check", RailPlace.App),
        new Page("settings", "Settings", RailPlace.App),
    ];

    private readonly List<ToastEventArgs> toasts = [];
    private PageViewModel current;

    public RailViewModelTests() => current = pages[0];

    [TestMethod]
    public void The_rail_has_the_days_work_then_the_runbooks_then_the_app_each_under_its_section()
    {
        RailViewModel rail = Rail(RailLayout.Empty);

        Assert.AreEqual(
            "# Workspace|Incidents*|Hunting|# Runbooks|[Team runbooks 2 open]|  Team A|  Team B|My runbooks v|  Mine A|  Mine B|# App|Setup check|Settings",
            Drawn(rail));
        SpokenLines.AssertEachSaysWhatItIs(rail);
    }

    [TestMethod]
    public void Pinned_runbooks_come_first_and_own_runbooks_sit_in_their_folders_before_the_loose_ones()
    {
        RailViewModel rail = Rail(RailLayout.Empty.Pin("runs/team-b").Pin("runs/mine-a").MoveTo("runs/mine-b", "Weekly").AddFolder("Empty"));

        Assert.AreEqual(
            "# Workspace|Incidents*|Hunting|# Runbooks|Team B pin|Mine A pin|[Team runbooks 1 open]|  Team A|My runbooks v|  [Weekly 1 open]|    Mine B|  [Empty 0 open]|# App|Setup check|Settings",
            Drawn(rail));
    }

    [TestMethod]
    public void A_group_closed_hides_its_runbooks_and_shows_how_many_and_opens_again()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.MoveTo("runs/mine-b", "Weekly"));
        RailViewModel rail = Rail(keeper);

        Group(rail, "Team runbooks").ToggleCommand.Execute(null);
        Group(rail, "Weekly").ToggleCommand.Execute(null);
        Assert.Contains("|[Team runbooks 2 closed]|My runbooks v|  [Weekly 1 closed]|  Mine A|", Drawn(rail));

        PageEntry(rail, "My runbooks").ToggleCommand.Execute(null);
        Assert.Contains("|My runbooks >|# App|", Drawn(rail));
        Assert.AreEqual("team folder:Weekly mine", string.Join(' ', keeper.Layout.Closed));

        PageEntry(rail, "My runbooks").ToggleCommand.Execute(null);
        Group(rail, "Team runbooks").ToggleCommand.Execute(null);
        Assert.Contains("|[Team runbooks 2 open]|  Team A|", Drawn(rail));
    }

    [TestMethod]
    public void Showing_a_runbook_inside_a_closed_group_opens_it_so_the_page_on_show_is_in_sight()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.MoveTo("runs/mine-b", "Weekly").Toggle(RailLayout.MineKey).Toggle(RailLayout.FolderKey("Weekly")).Toggle(RailLayout.TeamKey));
        RailViewModel rail = Rail(keeper);

        Show(rail, pages[6]);
        Assert.Contains("|My runbooks v|  [Weekly 1 open]|    Mine B*|", Drawn(rail));

        Show(rail, pages[2]);
        Assert.Contains("|[Team runbooks 2 open]|  Team A*|", Drawn(rail));
        Assert.IsEmpty(keeper.Layout.Closed);
    }

    [TestMethod]
    public void Choosing_a_line_shows_its_page_and_marks_it()
    {
        RailViewModel rail = Rail(RailLayout.Empty);

        PageEntry(rail, "Hunting").ShowCommand.Execute(null);
        rail.OnCurrentChanged();

        Assert.AreEqual("Hunting", current.Name, "The shell tells the rail when the page on show changes.");
        Assert.AreEqual("Hunting", rail.Entries.OfType<RailPageEntry>().Single(entry => entry.IsCurrent).Page.Name);
    }

    [TestMethod]
    public void A_runbooks_menu_pins_it_and_an_own_runbooks_menu_moves_it_between_folders()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.AddFolder("Daily").AddFolder("Weekly"));
        RailViewModel rail = Rail(keeper);

        Assert.AreEqual("Pin to top", Menu(PageEntry(rail, "Team A")));
        Assert.AreEqual("Edit|Make a copy|Pin to top|Move to Daily|Move to Weekly|Move to new folder|Delete...", Menu(PageEntry(rail, "Mine A")));
        Assert.AreEqual(string.Empty, Menu(PageEntry(rail, "Incidents")));
        Assert.IsFalse(PageEntry(rail, "Incidents").HasMenu);

        Do(PageEntry(rail, "Mine A"), "Move to Weekly");
        Assert.AreEqual("Edit|Make a copy|Pin to top|Move to Daily|Move to new folder|Remove from Weekly|Delete...", Menu(PageEntry(rail, "Mine A")));
        Do(PageEntry(rail, "Mine A"), "Pin to top");
        Assert.AreEqual("Unpin", Menu(PageEntry(rail, "Mine A")).Split('|')[2]);
        Assert.Contains("|Mine A pin|", Drawn(rail));

        Do(PageEntry(rail, "Mine A"), "Unpin");
        Do(PageEntry(rail, "Mine A"), "Remove from Weekly");
        Assert.AreEqual("Daily: Weekly:", string.Join(' ', keeper.Layout.Folders.Select(folder => $"{folder.Name}:{string.Join(',', folder.Pages)}")));
        Assert.IsEmpty(keeper.Layout.Pinned);
    }

    [TestMethod]
    public void A_new_folder_takes_the_runbook_and_its_name_is_ready_to_type_over()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.AddFolder("New folder").Toggle(RailLayout.MineKey));
        RailViewModel rail = Rail(keeper);
        Show(rail, pages[5]);

        Do(PageEntry(rail, "Mine A"), "Move to new folder");
        RailGroupEntry made = Group(rail, "New folder 2");

        Assert.IsTrue(made.IsRenaming);
        Assert.AreEqual("New folder 2", made.EditName);
        made.EditName = "  Daily  ";
        made.CommitRenameCommand.Execute(null);
        Assert.Contains("|My runbooks v|  [New folder 0 open]|  [Daily 1 open]|    Mine A*|  Mine B|", Drawn(rail));
        Assert.AreEqual("Rename|Delete folder (runbooks are kept)|New folder", Menu(Group(rail, "Daily")));
        Assert.IsFalse(Group(rail, "Team runbooks").HasMenu);
    }

    [TestMethod]
    public void My_runbooks_menu_and_a_folders_make_an_empty_folder_whose_name_is_ready_to_type_over()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.Toggle(RailLayout.MineKey));
        RailViewModel rail = Rail(keeper);

        Assert.AreEqual("New folder", Menu(PageEntry(rail, "My runbooks")));
        Do(PageEntry(rail, "My runbooks"), "New folder");
        RailGroupEntry made = Group(rail, "New folder");
        Assert.AreEqual((true, "New folder"), (made.IsRenaming, made.EditName));
        made.EditName = "Weekly";
        made.CommitRenameCommand.Execute(null);

        Do(Group(rail, "Weekly"), "New folder");
        Group(rail, "New folder").CancelRenameCommand.Execute(null);

        Assert.Contains("|My runbooks v|  [Weekly 0 open]|  [New folder 0 open]|  Mine A|  Mine B|", Drawn(rail));
        Assert.IsEmpty(toasts);
    }

    [TestMethod]
    public void An_own_runbook_dropped_on_a_folder_or_a_runbook_in_one_goes_in_and_on_my_runbooks_comes_out()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.MoveTo("runs/mine-b", "Weekly").AddFolder("Daily"));
        RailViewModel rail = Rail(keeper);

        Assert.IsTrue(rail.CanDrop(Group(rail, "Weekly"), "runs/mine-a"));
        rail.Drop(Group(rail, "Weekly"), "runs/mine-a");
        Assert.AreEqual("Weekly:runs/mine-b,runs/mine-a Daily:", Folders(keeper));

        Assert.IsFalse(rail.CanDrop(PageEntry(rail, "Mine B"), "runs/mine-a"), "Already in the folder the runbook is in.");
        rail.Drop(PageEntry(rail, "Mine B"), "runs/mine-a");
        Assert.IsTrue(!rail.CanDrop(PageEntry(rail, "Mine A"), "runs/mine-b"));

        rail.Drop(Group(rail, "Daily"), "runs/mine-b");
        Assert.IsTrue(rail.CanDrop(PageEntry(rail, "Mine B"), "runs/mine-a"), "A runbook in a folder takes another into it.");
        rail.Drop(PageEntry(rail, "Mine B"), "runs/mine-a");
        Assert.AreEqual("Weekly: Daily:runs/mine-b,runs/mine-a", Folders(keeper));

        Assert.IsTrue(rail.CanDrop(PageEntry(rail, "My runbooks"), "runs/mine-a"));
        rail.Drop(PageEntry(rail, "My runbooks"), "runs/mine-a");
        Assert.AreEqual("Weekly: Daily:runs/mine-b", Folders(keeper));
        Assert.IsFalse(rail.CanDrop(PageEntry(rail, "My runbooks"), "runs/mine-a"), "Already in no folder.");

        // A team runbook, a page that is not a runbook, and lines that are not folders take nothing.
        Assert.IsFalse(rail.CanDrop(Group(rail, "Daily"), "runs/team-a"));
        Assert.IsFalse(rail.CanDrop(Group(rail, "Daily"), "incidents"));
        Assert.IsFalse(rail.CanDrop(Group(rail, "Team runbooks"), "runs/mine-a"));
        Assert.IsFalse(rail.CanDrop(PageEntry(rail, "Team A"), "runs/mine-a"));
        Assert.IsFalse(rail.CanDrop(PageEntry(rail, "Incidents"), "runs/mine-a"));
        Assert.IsFalse(rail.CanDrop(rail.Entries.OfType<RailSectionEntry>().First(), "runs/mine-a"));
        rail.Drop(PageEntry(rail, "Incidents"), "runs/mine-a");
        Assert.AreEqual("Weekly: Daily:runs/mine-b", Folders(keeper));
        Assert.ThrowsExactly<ArgumentNullException>(() => rail.CanDrop(null!, "runs/mine-a"));
    }

    [TestMethod]
    public void A_folders_name_that_is_taken_or_cannot_be_used_is_refused_and_escape_leaves_it_alone()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty.AddFolder("Daily").AddFolder("Weekly"));
        RailViewModel rail = Rail(keeper);

        Rename(rail, "Weekly", "daily");
        Rename(rail, "Weekly", new string('x', 41));
        Rename(rail, "Weekly", "Weekly");
        RailGroupEntry weekly = Group(rail, "Weekly");
        weekly.StartRenameCommand.Execute(null);
        weekly.EditName = "Fortnightly";
        weekly.CancelRenameCommand.Execute(null);
        weekly.CommitRenameCommand.Execute(null);

        Assert.AreEqual(("Weekly", false), (weekly.EditName, weekly.IsRenaming));
        Assert.AreEqual("Daily Weekly", string.Join(' ', keeper.Layout.Folders.Select(folder => folder.Name)));
        Assert.AreEqual("A folder named daily already exists.:True|Folder name must be 1 to 40 characters.:True", string.Join('|', toasts.Select(note => $"{note.Text}:{note.IsFailure}")));

        Rename(rail, "Weekly", "weekly");
        Assert.AreEqual("Daily weekly", string.Join(' ', keeper.Layout.Folders.Select(folder => folder.Name)), "A folder's own name in another case is not taken.");
        Do(Group(rail, "Daily"), "Delete folder (runbooks are kept)");
        Assert.AreEqual("weekly", string.Join(' ', keeper.Layout.Folders.Select(folder => folder.Name)));
    }

    [TestMethod]
    public void A_layout_that_cannot_be_kept_still_changes_and_says_it_will_not_last()
    {
        RailViewModel rail = Rail(new RailLayoutKeeper(RailLayout.Empty, _ => false));

        Do(PageEntry(rail, "Team A"), "Pin to top");

        Assert.Contains("|Team A pin|", Drawn(rail));
        Assert.AreEqual("Couldn't save the rail layout. Changes last until the app closes.", toasts.Single().Text);
    }

    [TestMethod]
    public void A_page_put_on_the_rail_or_taken_off_shows_at_once_and_every_frame_sees_a_change()
    {
        RailLayoutKeeper keeper = new(RailLayout.Empty);
        RailViewModel rail = Rail(keeper);
        ObservableCollection<PageViewModel> others = [new Page("runs/mine-a", "Mine A", RailPlace.OwnRunbook)];
        RailViewModel other = new(new ReadOnlyObservableCollection<PageViewModel>(others), () => others[0], _ => { }, keeper, toasts.Add);

        pages.Insert(7, new Page("runs/mine-c", "Mine C", RailPlace.OwnRunbook));
        pages.RemoveAt(2);
        Do(PageEntry(rail, "Mine A"), "Pin to top");

        Assert.Contains("|Mine A pin|[Team runbooks 1 open]|  Team B|My runbooks v|  Mine B|  Mine C|", Drawn(rail));
        Assert.AreEqual("# Runbooks|Mine A pin*", Drawn(other));
    }

    [TestMethod]
    public void An_own_runbooks_menu_edits_it_or_asks_to_delete_it_in_the_builder()
    {
        RailViewModel rail = Rail(RailLayout.Empty);
        Builder builder = (Builder)pages[4];

        Do(PageEntry(rail, "Mine A"), "Edit");
        Assert.AreEqual(("runs/mine-a", false), builder.Asked[^1]);
        Assert.AreSame(builder, current);

        current = pages[0];
        Do(PageEntry(rail, "Mine B"), "Delete...");
        Assert.AreEqual(("runs/mine-b", true), builder.Asked[^1]);
        Assert.AreSame(builder, current);

        // A runbook the builder does not have leaves the page as it was.
        current = pages[0];
        builder.Has = false;
        Do(PageEntry(rail, "Mine A"), "Delete...");
        Assert.AreSame(pages[0], current);
    }

    [TestMethod]
    public void An_own_runbooks_menu_makes_a_copy_of_it_in_the_builder()
    {
        RailViewModel rail = Rail(RailLayout.Empty);
        Builder builder = (Builder)pages[4];

        Do(PageEntry(rail, "Mine B"), "Make a copy");
        Assert.AreEqual("runs/mine-b", builder.Copied[^1]);
        Assert.AreSame(builder, current);

        // A runbook the builder does not have leaves the page as it was.
        current = pages[0];
        builder.Has = false;
        Do(PageEntry(rail, "Mine A"), "Make a copy");
        Assert.AreSame(pages[0], current);
        Assert.AreEqual("Pin to top", Menu(PageEntry(rail, "Team A")), "A team runbook is copied in the builder, where its copy is made.");
    }

    [TestMethod]
    public void Without_a_builder_the_edit_and_delete_items_do_nothing()
    {
        pages[4] = new Page("builder", "My runbooks", RailPlace.OwnRunbooks);
        RailViewModel rail = Rail(RailLayout.Empty);

        Do(PageEntry(rail, "Mine A"), "Edit");
        Do(PageEntry(rail, "Mine A"), "Make a copy");

        Assert.AreSame(pages[0], current);
    }

    [TestMethod]
    public void Without_a_my_runbooks_page_own_runbooks_sit_at_the_edge()
    {
        pages.RemoveAt(4);

        Assert.Contains("|[Team runbooks 2 open]|  Team A|  Team B|Mine A|Mine B|# App|", Drawn(Rail(RailLayout.Empty)));
        Assert.ThrowsExactly<ArgumentNullException>(() => new RailViewModel(null!, () => current, _ => { }, new RailLayoutKeeper(RailLayout.Empty), _ => { }));
    }

    private static string Folders(RailLayoutKeeper keeper) => string.Join(' ', keeper.Layout.Folders.Select(folder => $"{folder.Name}:{string.Join(',', folder.Pages)}"));

    private RailViewModel Rail(RailLayout layout) => Rail(new RailLayoutKeeper(layout));

    private RailViewModel Rail(RailLayoutKeeper keeper) =>
        new(new ReadOnlyObservableCollection<PageViewModel>(pages), () => current, page => current = page, keeper, toasts.Add);

    private void Show(RailViewModel rail, PageViewModel page)
    {
        current = page;
        rail.OnCurrentChanged();
    }

    private static void Rename(RailViewModel rail, string from, string to)
    {
        RailGroupEntry folder = Group(rail, from);
        folder.StartRenameCommand.Execute(null);
        folder.EditName = to;
        folder.CommitRenameCommand.Execute(null);
    }

    private static RailPageEntry PageEntry(RailViewModel rail, string name) => rail.Entries.OfType<RailPageEntry>().First(entry => entry.Page.Name == name);

    private static RailGroupEntry Group(RailViewModel rail, string title) => rail.Entries.OfType<RailGroupEntry>().Single(entry => entry.Title == title);

    private static string Menu(RailEntry entry) => string.Join('|', entry.Menu.Select(action => action.Header));

    private static void Do(RailEntry entry, string header) => entry.Menu.Single(action => action.Header == header).Command.Execute(null);

    // Each line as text: a section as "# name", a group as "[name count open]", a page with "pin"
    // when pinned, " v" or " >" for the runbooks under it, and "*" when on show; two spaces a level in.
    private static string Drawn(RailViewModel rail) => string.Join('|', rail.Entries.Select(Line));

    private static string Line(RailEntry entry)
    {
        string indent = new(' ', entry.Depth * 2);
        return entry switch
        {
            RailSectionEntry section => "# " + section.Title,
            RailGroupEntry group => $"{indent}[{group.Title} {group.CountText} {(group.IsOpen ? "open" : "closed")}]",
            RailPageEntry page => indent + page.Page.Name + (page.IsPinned ? " pin" : string.Empty) + (page.IsOpen switch { true => " v", false => " >", null => string.Empty }) + (page.IsCurrent ? "*" : string.Empty),
            _ => "?",
        };
    }

    private sealed class Page(string id, string name, RailPlace place) : PageViewModel(id, name)
    {
        public override RailPlace Place => place;
    }

    // The My runbooks page, noting each runbook it was asked to open or copy.
    private sealed class Builder() : PageViewModel("builder", "My runbooks"), IEditsRunbooks
    {
        public List<(string Page, bool Delete)> Asked { get; } = [];

        public List<string> Copied { get; } = [];

        public bool Has { get; set; } = true;

        public override RailPlace Place => RailPlace.OwnRunbooks;

        public bool Edit(string pageId, bool askDelete)
        {
            Asked.Add((pageId, askDelete));
            return Has;
        }

        public bool Copy(string pageId)
        {
            Copied.Add(pageId);
            return Has;
        }
    }
}
