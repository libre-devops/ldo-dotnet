using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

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

    // A new alerts check starts as a daily one would want it: the last day's high alerts not
    // resolved, expecting none. One read from the file keeps what it says.
    [TestMethod]
    public void An_alerts_step_starts_as_a_daily_check_and_keeps_what_it_was_given()
    {
        AlertsStepViewModel fresh = new("alerts");
        Assert.AreEqual("Unresolved alerts, high · over 24h · expects none", fresh.Summary);
        AlertsStepSettings made = (AlertsStepSettings)fresh.ToSettings(["sign-in"], "here");
        Assert.AreEqual((HuntWindow.LastDay, "high", true, HuntExpect.NoRows, "sign-in"), (made.Window, made.Severity, made.OpenOnly, made.Expect, made.Basics.After.Single()));

        AlertsStepViewModel written = new("alerts", new AlertsStepSettings(new StepBasics("alerts", "Mine", null, [], "here"), HuntWindow.LastWeek, null, OpenOnly: false, HuntExpect.Anything));
        Assert.AreEqual(("Mine", "All alerts, any severity · over 7d"), (written.Name, written.Summary));
        written.Severity.ChooseCommand.Execute(written.Severity.Choices.Single(choice => choice.Value == "medium"));
        Assert.AreEqual("All alerts, medium and above · over 7d", written.Summary);
        AlertsStepSettings kept = (AlertsStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((HuntWindow.LastWeek, "medium", false, HuntExpect.Anything), (kept.Window, kept.Severity, kept.OpenOnly, kept.Expect));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("alerts"), "alerts-2"));
    }
    [TestMethod]
    public void An_expiry_step_starts_a_month_ahead_on_the_app_registrations_and_keeps_what_it_was_given()
    {
        ExpiryStepViewModel fresh = new("expiry");
        Assert.AreEqual("Ended or ending within 30 days", fresh.Summary);
        ExpiryStepSettings made = (ExpiryStepSettings)fresh.ToSettings([], "here");
        Assert.AreEqual((30, false), (made.Days, made.ServicePrincipals));

        ExpiryStepViewModel written = new("expiry", new ExpiryStepSettings(new StepBasics("expiry", null, null, [], "here"), 7, ServicePrincipals: true));
        Assert.AreEqual("Ended or ending within 7 days · enterprise apps too", written.Summary);
        written.Days.ChooseCommand.Execute(written.Days.Choices.Single(choice => choice.Value == "90"));
        written.Apps.ChooseCommand.Execute(written.Apps.Choices.Single(choice => choice.Value == "registrations"));
        ExpiryStepSettings kept = (ExpiryStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((90, false, "Ended or ending within 90 days"), (kept.Days, kept.ServicePrincipals, written.Summary));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("expiry"), "expiry-2"));
    }

    [TestMethod]
    public void An_approvals_step_has_nothing_to_set_and_counts_as_a_check()
    {
        BuilderStepViewModel approvals = BuilderStepViewModel.New(StepBlock.Of("approvals"), "approvals");

        Assert.AreEqual(("Lists the PIM requests waiting on you to approve them, and expects none.", true), (approvals.Summary, approvals.IsCheck));
        _ = Assert.IsInstanceOfType<ApprovalsStepSettings>(approvals.ToSettings([], "here"));
        _ = Assert.IsInstanceOfType<PlainStepViewModel>(BuilderStepViewModel.From(new ApprovalsStepSettings(new StepBasics("approvals", null, null, [], "here"))));
    }
}
