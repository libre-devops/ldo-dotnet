using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class RailLayoutTests
{
    [TestMethod]
    public void Pinning_twice_pins_once_and_unpinning_takes_it_off()
    {
        RailLayout layout = RailLayout.Empty.Pin("runs/a").Pin("runs/b").Pin("runs/a");

        Assert.AreEqual("runs/a runs/b", string.Join(' ', layout.Pinned));
        Assert.IsTrue(layout.IsPinned("runs/b"));
        Assert.AreEqual("runs/b", string.Join(' ', layout.Unpin("runs/a").Pinned));
        Assert.AreSame(layout, layout.Pin("runs/a"), "Pinning what is pinned changes nothing.");
    }

    [TestMethod]
    public void A_runbook_is_in_one_folder_at_a_time_and_moving_it_makes_the_folder()
    {
        RailLayout layout = RailLayout.Empty.MoveTo("runs/a", "Daily").MoveTo("runs/b", "Daily").MoveTo("runs/a", "Weekly");

        Assert.AreEqual("Daily:runs/b Weekly:runs/a", Folders(layout));
        Assert.AreEqual("Weekly", layout.FolderOf("runs/a"));
        Assert.IsNull(layout.FolderOf("runs/c"));
        Assert.AreEqual("Daily:runs/b Weekly:", Folders(layout.OutOfFolder("runs/a")));
    }

    [TestMethod]
    public void A_folder_renamed_keeps_its_runbooks_and_whether_it_is_closed_and_one_deleted_lets_them_go()
    {
        RailLayout layout = RailLayout.Empty.MoveTo("runs/a", "Daily").Toggle(RailLayout.FolderKey("Daily")).Toggle(RailLayout.TeamKey);

        RailLayout renamed = layout.RenameFolder("Daily", "Every day");
        Assert.AreEqual("Every day:runs/a", Folders(renamed));
        Assert.AreEqual("folder:Every day team", string.Join(' ', renamed.Closed));

        RailLayout deleted = renamed.DeleteFolder("Every day");
        Assert.AreEqual(("", "team"), (Folders(deleted), string.Join(' ', deleted.Closed)));
        Assert.IsNull(deleted.FolderOf("runs/a"));
    }

    [TestMethod]
    public void Toggling_closes_and_opens_a_group_and_opening_an_open_one_changes_nothing()
    {
        RailLayout closed = RailLayout.Empty.Toggle(RailLayout.MineKey);

        Assert.IsTrue(closed.IsClosed(RailLayout.MineKey));
        Assert.IsFalse(closed.Toggle(RailLayout.MineKey).IsClosed(RailLayout.MineKey));
        Assert.IsFalse(closed.Open(RailLayout.MineKey).IsClosed(RailLayout.MineKey));
        Assert.AreSame(RailLayout.Empty, RailLayout.Empty.Open(RailLayout.MineKey));
    }

    [TestMethod]
    public void A_new_folders_name_is_one_no_folder_has_whatever_its_case()
    {
        RailLayout layout = RailLayout.Empty.AddFolder("New folder").AddFolder("new folder 2");

        Assert.AreEqual("New folder 3", layout.FreeName("New folder"));
        Assert.AreEqual("Weekly", layout.FreeName("Weekly"));
        Assert.AreSame(layout, layout.AddFolder("New folder"));
    }

    [TestMethod]
    [DataRow("Weekly", true)]
    [DataRow("  Weekly  ", true)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    [DataRow("a\tb", false)]
    [DataRow("1234567890123456789012345678901234567890", true)]
    [DataRow("12345678901234567890123456789012345678901", false)]
    public void A_folders_name_is_one_to_forty_characters_with_no_control_characters(string name, bool good)
    {
        Assert.AreEqual(good, RailLayout.IsGoodName(name));
        Assert.ThrowsExactly<ArgumentNullException>(() => RailLayout.IsGoodName(null!));
    }

    [TestMethod]
    public void The_keeper_keeps_each_change_says_so_and_leaves_a_change_to_nothing_alone()
    {
        List<RailLayout> kept = [];
        int changed = 0;
        RailLayoutKeeper keeper = new(RailLayout.Empty, layout =>
        {
            kept.Add(layout);
            return kept.Count < 2;
        });
        keeper.Changed += (_, _) => changed++;

        Assert.IsTrue(keeper.Change(layout => layout.Pin("runs/a")));
        Assert.IsTrue(keeper.Change(layout => layout.Pin("runs/a")), "Nothing changed, so nothing is written.");
        Assert.IsFalse(keeper.Change(layout => layout.Pin("runs/b")));

        Assert.AreEqual((2, 2, "runs/a runs/b"), (kept.Count, changed, string.Join(' ', keeper.Layout.Pinned)));
        Assert.ThrowsExactly<ArgumentNullException>(() => keeper.Change(null!));
        Assert.IsTrue(new RailLayoutKeeper(RailLayout.Empty).Change(layout => layout.Pin("runs/a")), "With nowhere to keep it, it lasts the session.");
    }

    private static string Folders(RailLayout layout) => string.Join(' ', layout.Folders.Select(folder => $"{folder.Name}:{string.Join(',', folder.Pages)}"));
}
