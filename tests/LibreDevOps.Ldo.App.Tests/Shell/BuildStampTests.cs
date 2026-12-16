using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class BuildStampTests
{
    private const string Commit = "9589eef0c1d2e3f405162738495a6b7c8d9e0f1a";

    [TestMethod]
    public void A_build_between_releases_shows_the_commit_it_was_made_from()
    {
        BuildStamp stamp = BuildStamp.From($"0.1.0+{Commit}", "0.0.0", release: false);

        Assert.AreEqual(("0.1.0", Commit, "dev 9589eef", $"0.1.0+{Commit}"), (stamp.Version, stamp.Commit, stamp.Shown, stamp.Full));
    }

    [TestMethod]
    public void A_release_shows_its_version_and_still_knows_its_commit()
    {
        BuildStamp stamp = BuildStamp.From($"0.2.0+{Commit}", "0.0.0", release: true);

        Assert.AreEqual(("0.2.0", $"0.2.0+{Commit}"), (stamp.Shown, stamp.Full));
    }

    [TestMethod]
    [DataRow(null, "1.0.0", DisplayName = "no informational version")]
    [DataRow("", "1.0.0", DisplayName = "an empty one")]
    [DataRow("0.3.0", "0.3.0", DisplayName = "one without a commit")]
    [DataRow("0.3.0+", "0.3.0", DisplayName = "a plus with nothing after it")]
    [DataRow("0.3.0+local build", "0.3.0", DisplayName = "something after the plus that is not a commit")]
    public void A_build_that_does_not_say_its_commit_shows_its_version(string? informational, string shown)
    {
        BuildStamp stamp = BuildStamp.From(informational, "1.0.0", release: false);

        Assert.AreEqual((shown, null, shown), (stamp.Shown, stamp.Commit, stamp.Full));
    }

    [TestMethod]
    public void A_short_commit_is_shown_whole() => Assert.AreEqual("dev abc12", BuildStamp.From("0.1.0+abc12", "0.0.0", release: false).Shown);

    [TestMethod]
    public void The_apps_own_assembly_is_read_for_its_version_and_whether_it_was_released()
    {
        BuildStamp stamp = BuildStamp.Read(typeof(BuildStamp).Assembly);

        Assert.AreEqual(typeof(BuildStamp).Assembly.GetName().Version!.ToString(3), stamp.Version);
        Assert.ThrowsExactly<ArgumentNullException>(() => BuildStamp.Read(null!));
    }
}
