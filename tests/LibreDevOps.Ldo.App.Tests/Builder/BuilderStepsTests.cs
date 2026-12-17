using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderStepsTests
{
    [TestMethod]
    public void A_hunt_steps_query_is_checked_as_it_is_typed_and_a_mistake_keeps_it_from_being_saved()
    {
        HuntStepViewModel hunt = new("devices") { Name = "Devices", Number = 2 };
        Assert.IsFalse(hunt.HasFindings, "Nothing typed, nothing found: the step asks for a query instead.");
        Assert.AreEqual("Step 2: write the hunt's query.", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01";

        HuntFindingViewModel open = hunt.Findings.Single();
        Assert.AreEqual(("kql.literal.open", true), (open.Code, open.IsError));
        Assert.AreEqual($"Step 2: the query has a mistake at 2:23: {open.Message}", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01\"";
        Assert.IsFalse(hunt.HasFindings);
        Assert.IsNull(hunt.Problem());
    }

    // Microsoft's parser, once it is turned on: what it says about Defender's tables is a warning, which saves.
    [TestMethod]
    public void With_microsofts_parser_a_warning_is_listed_and_still_saves_and_a_workspace_is_checked_for_its_text_alone()
    {
        HuntStepViewModel hunt = new("signins") { Name = "Sign-ins", Number = 1, Checks = new KqlChecks(usesMicrosoft: true), Query = "DeviceLogonEvents | where" };

        Assert.AreEqual("kql.kusto", hunt.Findings.Single().Code);
        Assert.IsNotNull(hunt.Problem());

        hunt.Query = "SigninLogs | take 5";
        Assert.IsFalse(hunt.Findings.Single().IsError);
        Assert.IsNull(hunt.Problem());

        hunt.Workspace = "law-soc";
        Assert.IsFalse(hunt.HasFindings);
    }

    [TestMethod]
    public void Given_other_checks_it_checks_again_and_none_is_no_checks_at_all()
    {
        HuntStepViewModel hunt = new("h") { Query = "DeviceLogonEvents | where" };
        Assert.IsFalse(hunt.HasFindings);

        hunt.Checks = new KqlChecks(usesMicrosoft: true);

        Assert.IsTrue(hunt.HasFindings);
        Assert.ThrowsExactly<ArgumentNullException>(() => hunt.Checks = null!);
    }
}
