using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class LookKeeperTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-look-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "look.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_change_to_one_part_keeps_the_rest_as_it_was()
    {
        LookKeeper keeper = new(File);

        Assert.IsTrue(keeper.Change(look => look with { Zoom = 1.4 }));
        Assert.IsTrue(keeper.Change(look => look with { Theme = ThemeChoice.Dark }));

        Assert.AreEqual(new Look(1.4, ThemeChoice.Dark), keeper.Current);
        Assert.AreEqual(keeper.Current, new LookKeeper(File).Current);
    }

    [TestMethod]
    public void It_needs_a_file_and_a_change()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new LookKeeper(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new LookKeeper(File).Change(null!));
    }
}
