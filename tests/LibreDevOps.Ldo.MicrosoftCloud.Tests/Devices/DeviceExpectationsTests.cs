using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Devices;

[TestClass]
public sealed class DeviceExpectationsTests
{
    [TestMethod]
    public void By_default_a_device_is_expected_in_entra_and_onboarded_as_the_cli_has_it()
    {
        DeviceExpectations expected = new();

        Assert.AreEqual("entra defender", string.Join(' ', expected.Checks.Select(check => check.Key)));
        Assert.AreEqual((true, true, false), (expected.NeedsEntra, expected.NeedsDefender, expected.NeedsIntune));
    }

    [TestMethod]
    public void Every_check_asked_is_a_check_in_the_order_shown()
    {
        DeviceExpectations expected = new()
        {
            InEntra = false,
            Onboarded = false,
            Active = true,
            Tags = ["Finance"],
            DeviceGroups = ["Laptops"],
            Groups = ["Finance laptops"],
            InIntune = true,
            Compliant = true,
        };

        Assert.AreEqual("active|tag Finance|device group Laptops|group Finance laptops|intune|compliant", string.Join('|', expected.Checks.Select(check => check.Key)));
        Assert.AreEqual("Active|Tag Finance|Device group Laptops|Group Finance laptops|In Intune|Compliant", string.Join('|', expected.Checks.Select(check => check.Label.ToString())));
        Assert.IsTrue(expected.NeedsEntra, "A group is read from Entra.");
    }

    [TestMethod]
    public void Expectations_that_check_nothing_are_refused_with_what_can_be_asked()
    {
        DeviceExpectations nothing = new() { InEntra = false, Onboarded = false };

        InputException error = Assert.ThrowsExactly<InputException>(nothing.RequireSome);

        Assert.AreEqual("Nothing is asked of the devices.", error.Message);
        Assert.AreEqual((false, false, false), (nothing.NeedsEntra, nothing.NeedsDefender, nothing.NeedsIntune));
    }

    [TestMethod]
    public void The_antivirus_checks_come_last_and_a_version_must_be_one()
    {
        DeviceExpectations expected = new() { AntivirusUpToDate = true, SignatureAtLeast = "1.419.0.0" };

        Assert.AreEqual("entra|defender|antivirus|signature at least 1.419.0.0", string.Join('|', expected.Checks.Select(check => check.Key)));
        Assert.AreEqual("Signature at least 1.419.0.0", expected.Checks[^1].Label.ToString());
        Assert.IsTrue(expected.NeedsAntivirus);
        Assert.IsFalse(new DeviceExpectations().NeedsAntivirus);
        Assert.ThrowsExactly<InputException>(new DeviceExpectations { SignatureAtLeast = "latest" }.RequireSome);
    }

    [TestMethod]
    public void A_report_is_complete_only_when_every_check_is_met()
    {
        DeviceCheckReport report = new("web01", [new CheckOutcome("entra", CheckStatus.Met, "present"), new CheckOutcome("defender", CheckStatus.Error, "refused")]);

        Assert.IsFalse(report.Complete);
        Assert.AreEqual("refused", report.Outcome("defender")?.Detail);
        Assert.IsNull(report.Outcome("intune"));
        Assert.IsTrue(new DeviceCheckReport("web01", [new CheckOutcome("entra", CheckStatus.Met, "present")]).Complete);
    }
}
