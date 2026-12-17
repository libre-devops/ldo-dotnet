using LibreDevOps.Ldo.App.ConditionalAccess;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.App.Tests.ConditionalAccess;

[TestClass]
public sealed class ConditionalAccessRowViewModelTests
{
    private const string Person = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string Group = "aaaaaaaa-0000-0000-0000-000000000002";
    private const string Role = "62e90394-69f5-4237-9190-012177145e10";
    private const string App = "aaaaaaaa-0000-0000-0000-000000000003";
    private const string Place = "aaaaaaaa-0000-0000-0000-000000000004";
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
    private static readonly SessionControls NoSession = new(null, false, string.Empty, false, string.Empty, false);

    [TestMethod]
    public void A_policy_reads_in_short_with_counts_of_ids_and_words_as_the_portal_says_them()
    {
        ConditionalAccessRowViewModel row = Row(Policy() with
        {
            Users = new([Person, "GuestsOrExternalUsers"], [Person]),
            Groups = new([Group], [Group]),
            Roles = new([Role], []),
            Applications = new(["All", App], [App]),
            Grants = ["mfa", "compliantDevice", "termsOfUse"],
            GrantOperator = "AND",
        });

        Assert.AreEqual("Guest or external users, 1 user, 1 group, 1 role, 2 excluded", row.UsersText);
        Assert.AreEqual("All resources, 1 app, 1 excluded", row.AppsText);
        Assert.AreEqual("MFA and compliant device and terms of use", row.GrantText);
        Assert.AreEqual(("On", "ON", "-"), (row.StateText, row.StateKey, row.SessionText));
    }

    [TestMethod]
    public void A_policy_naming_nothing_and_requiring_nothing_says_so()
    {
        ConditionalAccessRowViewModel row = Row(Policy() with { State = PolicyState.Off, UserActions = ["urn:user:registerdevice"] });

        Assert.AreEqual(("none", "Register or join devices", "-"), (row.UsersText, row.AppsText, row.GrantText));
        Assert.AreEqual(("Off", "OFF"), (row.StateText, row.StateKey));
    }

    [TestMethod]
    public void Grants_one_of_which_is_needed_are_joined_by_or_with_the_strength_last()
    {
        ConditionalAccessRowViewModel row = Row(Policy() with { State = PolicyState.ReportOnly, Grants = ["domainJoinedDevice", "approvedApplication", "compliantApplication", "passwordChange", "block", "customFactor"], GrantOperator = "OR", AuthenticationStrength = "Passwordless MFA" });

        Assert.AreEqual("Hybrid joined device or approved client app or app protection policy or password change or Block access or customFactor or authentication strength: Passwordless MFA", row.GrantText);
        Assert.AreEqual(("Report-only", "REPORT"), (row.StateText, row.StateKey));
    }

    [TestMethod]
    [DataRow(4.0, false, "Sign-in frequency: 4 hours")]
    [DataRow(48.0, false, "Sign-in frequency: 2 days")]
    [DataRow(36.0, false, "Sign-in frequency: 36 hours")]
    [DataRow(0.0, true, "Sign-in frequency: every time")]
    public void How_often_a_session_signs_in_again_is_said_in_hours_or_days(double hours, bool everyTime, string said)
    {
        SessionControls session = NoSession with { SignInEvery = hours > 0 ? TimeSpan.FromHours(hours) : null, SignInEveryTime = everyTime };

        Assert.AreEqual(said, Row(Policy() with { Session = session }).SessionText);
    }

    [TestMethod]
    public void Every_other_session_control_is_listed()
    {
        SessionControls session = new(null, false, "always", true, "blockDownloads", true);

        Assert.AreEqual("Persistent browser session: always, app-enforced restrictions, Defender for Cloud Apps: blockDownloads, resilience defaults disabled", Row(Policy() with { Session = session }).SessionText);
    }

    [TestMethod]
    public void Chosen_it_lists_every_part_it_has_with_ids_named_once_the_names_are_read()
    {
        ConditionalAccessRowViewModel row = Row(Policy() with
        {
            Users = new(["All"], [Person]),
            Roles = new([], [Role]),
            Applications = new(["All"], []),
            ClientApps = ["browser"],
            Platforms = new(["all"], ["linux"]),
            Locations = new(["All"], [Place, "AllTrusted"]),
            SignInRisk = ["high"],
            UserRisk = ["medium"],
            DeviceFilter = "exclude: device.isCompliant -eq True",
            Grants = ["block"],
        });
        Assert.AreEqual(Person, Fact(row, "users excluded"));

        row.ShowNames(new PolicyNames(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [Person] = "Emergency access", [Role] = "Global Administrator", [Place] = "Head office" }, []));

        Assert.AreEqual(
            "state: On|users: All users|users excluded: Emergency access|roles excluded: Global Administrator|apps: All resources|client apps: browser|platforms: any|platforms excluded: linux|locations: Any network or location|locations excluded: Head office, All trusted networks and locations|sign-in risk: high|user risk: medium|device filter: exclude: device.isCompliant -eq True|grant: Block access|created: 2026-01-02 03:04|modified: 2026-12-12 09:00|id: p1",
            string.Join('|', row.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.IsTrue(row.IsRecent);
        Assert.AreEqual("2026-12-12 09:00", row.ChangedText);
    }

    [TestMethod]
    public void A_policy_changed_more_than_a_week_ago_or_never_is_not_recent_and_one_never_changed_shows_when_it_was_made()
    {
        ConditionalAccessRowViewModel old = Row(Policy() with { Modified = Now.AddDays(-8) });
        ConditionalAccessRowViewModel unchanged = Row(Policy() with { Modified = null, Created = null });
        ConditionalAccessRowViewModel made = Row(Policy() with { Modified = null });

        Assert.IsFalse(old.IsRecent);
        Assert.AreEqual((false, "-"), (unchanged.IsRecent, unchanged.ChangedText));
        Assert.AreEqual("2026-01-02 03:04", made.ChangedText);
        Assert.AreEqual("users: none", string.Join('|', unchanged.Facts.Skip(1).Take(1).Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public void Words_typed_are_found_in_its_name_state_and_what_it_requires()
    {
        ConditionalAccessRowViewModel row = Row(Policy() with { Grants = ["mfa"] });

        Assert.IsTrue(row.Holds("admins") && row.Holds("mfa") && row.Holds("ON") && row.Holds("p1"));
        Assert.IsFalse(row.Holds("block"));
    }

    private static ConditionalAccessRowViewModel Row(ConditionalAccessPolicy policy) => new(policy, Now, TimeZoneInfo.Utc);

    private static string Fact(ConditionalAccessRowViewModel row, string label) => row.Facts.Single(fact => fact.Label == label).Value;

    private static ConditionalAccessPolicy Policy() => new(
        "p1",
        "MFA for admins",
        PolicyState.On,
        PolicyTargets.None,
        PolicyTargets.None,
        PolicyTargets.None,
        PolicyTargets.None,
        [],
        [],
        PolicyTargets.None,
        PolicyTargets.None,
        [],
        [],
        string.Empty,
        [],
        string.Empty,
        string.Empty,
        NoSession,
        new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
        new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero));
}
