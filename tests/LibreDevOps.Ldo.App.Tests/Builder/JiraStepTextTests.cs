using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class JiraStepTextTests
{
    [TestMethod]
    public void The_placeholders_are_the_inputs_then_the_date_and_the_runbook()
    {
        Assert.AreEqual("Placeholders: {device}, {ip}, {date}, {runbook}", JiraStepText.Placeholders(["device", "ip"]));
        Assert.AreEqual("Placeholders: {date}, {runbook}", JiraStepText.Placeholders([]));
    }

    [TestMethod]
    public void A_placeholder_the_runbook_does_not_have_is_named_with_those_it_has()
    {
        Assert.AreEqual(
            "Step 2: Comment uses {devise}, which isn't an input of this runbook. Available placeholders: {device}, {date}, {runbook}.",
            JiraStepText.Unknown(2, AppTexts.BuilderComment, "On {device}: {devise} and {devise}", ["device"]));
        Assert.IsNull(JiraStepText.Unknown(2, AppTexts.BuilderComment, "On {device}, {date}, {runbook}; {not a name}", ["device"]));
    }

    [TestMethod]
    public void Text_too_long_or_with_a_control_character_is_named_and_lines_and_tabs_are_not()
    {
        Assert.AreEqual("Step 2: Description must be up to 10,000 characters, with no control characters.", JiraStepText.Shape(2, AppTexts.BuilderIssueDescription, "Bell\u0007"));
        Assert.IsNotNull(JiraStepText.Shape(2, AppTexts.BuilderIssueDescription, new string('d', 10_001)));
        Assert.IsNull(JiraStepText.Shape(2, AppTexts.BuilderIssueDescription, "Line one\r\n\tLine two"));
    }

    [TestMethod]
    public void Text_kept_has_its_line_breaks_made_one_kind_and_blank_text_is_none()
    {
        Assert.AreEqual("Line one\nLine two", JiraStepText.Kept("Line one\r\nLine two"));
        Assert.IsNull(JiraStepText.Kept(" \r\n "));
    }
}
