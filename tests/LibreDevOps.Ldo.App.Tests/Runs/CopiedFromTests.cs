using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class CopiedFromTests
{
    // The daily checks with an alerts check after the sign-in, written as the app writes it.
    private const string Daily = /*lang=json,strict*/ """
        {
          "daily": {
            "name": "Daily checks",
            "purpose": "Checks the estate.",
            "inputs": [{ "as": "device", "kind": "device" }],
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "alerts", "kind": "alerts", "after": ["sign-in"], "window": "24h" },
              { "id": "updates", "kind": "hunt", "after": ["alerts"], "window": "7d", "expect": "none", "query": "DeviceInfo | where DeviceName == device" },
              { "id": "jira", "kind": "jira", "after": ["updates"], "issue": "OPS-123", "comment": "Checked {device}." }
            ]
          }
        }
        """;

    // The same runbook as a person might write it: keys in another order, a default written out, an
    // issue key in lower case, and every name and description reworded.
    private const string DailyAsWritten = /*lang=json,strict*/ """
        {
          "daily": {
            "steps": [
              { "kind": "sign-in", "id": "sign-in", "name": "Sign in first" },
              { "id": "alerts", "kind": "alerts", "source": "endpoint", "window": "24h", "after": ["sign-in"], "purpose": "Anything new overnight." },
              { "query": "DeviceInfo | where DeviceName == device", "expect": "none", "window": "7d", "id": "updates", "kind": "hunt", "after": ["alerts"], "name": "Behind on updates" },
              { "id": "jira", "kind": "jira", "after": ["updates"], "issue": "ops-123", "comment": "Checked {device}." }
            ],
            "inputs": [{ "kind": "device", "as": "device", "optional": false }],
            "purpose": "Our morning checks.",
            "name": "Morning checks"
          }
        }
        """;

    private static RunbookSettings Read(string json) => RunbookSettings.AllFrom(RunbookSettingsTests.File(json)).Single();

    [TestMethod]
    public void A_hash_is_sha_256_as_64_lower_case_hex_digits_and_stays_the_same_from_one_version_to_the_next()
    {
        string hash = CopiedFrom.HashOf(Read(Daily));

        // Every copy kept says its team runbook has changed if this does: change it only knowing that.
        Assert.AreEqual("660cb9df34339a9d8bb50389f38f3e6d18008edd35f0aff1aab8ab5cffa137e5", hash);
    }

    [TestMethod]
    public void A_hash_is_the_same_however_the_file_is_laid_out_and_whatever_its_names_and_descriptions_say()
    {
        RunbookSettings daily = Read(Daily);

        Assert.AreEqual(CopiedFrom.HashOf(daily), CopiedFrom.HashOf(Read(DailyAsWritten)));
        Assert.AreEqual(CopiedFrom.HashOf(daily), CopiedFrom.HashOf(daily with { CopiedFrom = new CopiedFrom("other", "Other", new string('0', 64)) }));
    }

    [TestMethod]
    [DataRow("\"window\": \"24h\"", "\"window\": \"1h\"", DisplayName = "A check's window")]
    [DataRow("DeviceName == device", "DeviceName != device", DisplayName = "A hunt's query")]
    [DataRow("\"expect\": \"none\"", "\"expect\": \"some\"", DisplayName = "What a check expects")]
    [DataRow("\"OPS-123\"", "\"OPS-124\"", DisplayName = "The issue a record goes to")]
    [DataRow("Checked {device}.", "Checked {device} today.", DisplayName = "A comment's words")]
    [DataRow("\"after\": [\"updates\"]", "\"after\": [\"alerts\"]", DisplayName = "What a step waits for")]
    [DataRow("{ \"as\": \"device\", \"kind\": \"device\" }", "{ \"as\": \"device\", \"kind\": \"device\", \"optional\": true }", DisplayName = "What it asks for at Run")]
    [DataRow("\"kind\": \"alerts\",", "\"kind\": \"alerts\", \"source\": \"all\",", DisplayName = "Where alerts are read from")]
    [DataRow("{ \"id\": \"sign-in\", \"kind\": \"sign-in\" }", "{ \"id\": \"sign-in\", \"kind\": \"sign-in\", \"profile\": \"contoso-demo\" }", DisplayName = "The profile it runs on")]
    public void A_hash_changes_with_anything_a_run_does(string from, string to)
    {
        string changed = Daily.Replace(from, to, StringComparison.Ordinal);
        Assert.AreNotEqual(Daily, changed);

        Assert.AreNotEqual(CopiedFrom.HashOf(Read(Daily)), CopiedFrom.HashOf(Read(changed)));
    }

    [TestMethod]
    public void A_link_to_a_team_runbook_keeps_its_id_its_name_and_its_hash_as_read_now()
    {
        RunbookSettings daily = Read(Daily);

        Assert.AreEqual(new CopiedFrom("daily", "Daily checks", CopiedFrom.HashOf(daily)), CopiedFrom.Of(daily));
    }
}
