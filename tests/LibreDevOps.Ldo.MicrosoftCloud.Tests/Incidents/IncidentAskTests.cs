using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentAskTests
{
    public static IEnumerable<object?[]> Asks =>
    [
        [new IncidentAsk(), "incident.ask.nothing"],
        [new IncidentAsk { Comment = "   " }, "incident.ask.nothing"],
        [new IncidentAsk { Status = "awaitingAction" }, "incident.ask.status"],
        [new IncidentAsk { Status = "redirected" }, "incident.ask.status"],
        [new IncidentAsk { Determination = "malware" }, "incident.ask.determination.alone"],
        [new IncidentAsk { Classification = "benign", Determination = "other" }, "incident.ask.classification"],
        [new IncidentAsk { Classification = "truePositive" }, "incident.ask.determination"],
        [new IncidentAsk { Classification = "falsePositive", Determination = "malware" }, "incident.ask.determination"],
        [new IncidentAsk { Classification = "unknown", Determination = "malware" }, "incident.ask.determination"],
        [new IncidentAsk { Status = "active", ResolvingComment = "why" }, "incident.ask.resolving.only"],
        [new IncidentAsk { Owner = "a\nb" }, "incident.ask.one.line"],
        [new IncidentAsk { AddTags = [" "] }, "incident.ask.one.line"],
        [new IncidentAsk { RemoveTags = ["x\ty"] }, "incident.ask.one.line"],
        [new IncidentAsk { AddTags = ["BEC"], RemoveTags = ["bec"] }, "incident.ask.tag.both"],
        [new IncidentAsk { Owner = string.Empty }, null],
        [new IncidentAsk { OwnerIsMe = true }, null],
        [new IncidentAsk { Status = "inProgress" }, null],
        [new IncidentAsk { Classification = "unknown" }, null],
        [new IncidentAsk { Classification = "truePositive", Determination = "multiStagedAttack" }, null],
        [new IncidentAsk { Classification = "informationalExpectedActivity", Determination = "securityTesting", Status = "resolved", ResolvingComment = "A drill." }, null],
        [new IncidentAsk { AddTags = ["BEC"], RemoveTags = ["Old"] }, null],
        [new IncidentAsk { Comment = "Looking." }, null],
    ];

    [TestMethod]
    [DynamicData(nameof(Asks))]
    public void An_ask_is_checked_before_anything_is_read(IncidentAsk ask, string? code) =>
        Assert.AreEqual(code, ask.Problem()?.Code);

    [TestMethod]
    public void Each_classification_takes_its_own_determinations_as_graphs_update_writes_them()
    {
        Assert.AreEqual("active inProgress resolved", string.Join(' ', IncidentVerdicts.Statuses));
        Assert.AreEqual("multiStagedAttack maliciousUserActivity compromisedAccount malware phishing unwantedSoftware other", string.Join(' ', IncidentVerdicts.DeterminationsOf("truePositive")));
        Assert.AreEqual("securityTesting lineOfBusinessApplication confirmedActivity other", string.Join(' ', IncidentVerdicts.DeterminationsOf("informationalExpectedActivity")));
        Assert.AreEqual("notMalicious notEnoughDataToValidate other", string.Join(' ', IncidentVerdicts.DeterminationsOf("falsePositive")));
        Assert.AreEqual("unknown", string.Join(' ', IncidentVerdicts.DeterminationsOf("unknown")));
    }
}
