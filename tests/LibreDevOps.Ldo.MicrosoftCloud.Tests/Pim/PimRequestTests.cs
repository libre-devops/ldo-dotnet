using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimRequestTests
{
    // Every status Microsoft documents for a request taken and not yet carried out, in Graph and
    // Resource Manager, in any case.
    [TestMethod]
    [DataRow("Granted")]
    [DataRow("PendingProvisioning")]
    [DataRow("pendingprovisioning")]
    [DataRow("PendingScheduleCreation")]
    [DataRow("ScheduleCreated")]
    [DataRow("Accepted")]
    [DataRow("PendingEvaluation")]
    [DataRow("PendingApprovalProvisioning")]
    [DataRow("AdminApproved")]
    [DataRow("ProvisioningStarted")]
    [DataRow("PendingExternalProvisioning")]
    public void A_status_PIM_has_taken_and_not_carried_out_is_under_way(string status) => Assert.IsTrue(PimRequest.IsUnderWay(status));

    // Done, refused, ended, waiting on a person, or not said: none of them is under way.
    [TestMethod]
    [DataRow("Provisioned")]
    [DataRow("PendingApproval")]
    [DataRow("PendingAdminDecision")]
    [DataRow("Denied")]
    [DataRow("Failed")]
    [DataRow("Canceled")]
    [DataRow("Revoked")]
    [DataRow("TimedOut")]
    [DataRow("")]
    [DataRow(null)]
    public void A_status_done_refused_or_waiting_on_a_person_is_not_under_way(string? status) => Assert.IsFalse(PimRequest.IsUnderWay(status));

    [TestMethod]
    public void An_activation_under_way_is_in_progress_until_the_time_it_asked_for_is_over()
    {
        PimRequest granted = Request("SelfActivate", "Granted", ends: null, duration: "PT1H");

        Assert.IsTrue(granted.InProgress(PimRoles.Noon.AddMinutes(59)));
        Assert.IsFalse(granted.InProgress(PimRoles.Noon.AddHours(1)), "Its hour is over: it was overtaken, not still in progress.");
        Assert.IsTrue((granted with { Ends = PimRoles.Noon.AddHours(2), Duration = string.Empty }).InProgress(PimRoles.Noon.AddHours(1)));
        Assert.IsTrue((granted with { Starts = null }).InProgress(PimRoles.Noon.AddMinutes(30)), "Without a start, the time it was made counts.");
    }

    [TestMethod]
    public void Another_action_another_status_or_an_end_that_cannot_be_told_is_not_in_progress()
    {
        DateTimeOffset soon = PimRoles.Noon.AddMinutes(1);

        Assert.IsFalse(Request("SelfDeactivate", "Granted").InProgress(soon));
        Assert.IsFalse(Request("AdminAssign", "PendingProvisioning").InProgress(soon));
        Assert.IsFalse(Request("SelfActivate", "Provisioned").InProgress(soon));
        Assert.IsFalse(Request("SelfActivate", "PendingApproval").InProgress(soon));
        Assert.IsFalse(Request("SelfActivate", "Granted", duration: string.Empty).InProgress(soon));
        Assert.IsFalse(Request("SelfActivate", "Granted", duration: "PT0S").InProgress(soon));
        Assert.IsFalse((Request("SelfActivate", "Granted") with { Starts = null, Created = null }).InProgress(soon));
    }

    private static PimRequest Request(string action, string status, DateTimeOffset? ends = null, string duration = "PT1H") =>
        PimRoles.Waits() with { Action = action, Status = status, Created = PimRoles.Noon, Starts = PimRoles.Noon, Ends = ends, Duration = duration };
}
