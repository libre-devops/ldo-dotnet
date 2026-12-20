using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraCreateScreenTests
{
    private static readonly JiraFieldValue[] Choices = [new("2", "High"), new("3", "Medium"), new("4", "Low")];

    [TestMethod]
    public void A_screen_says_what_it_takes_and_its_priorities_with_the_default()
    {
        JiraCreateScreen screen = Screen();

        Assert.AreEqual((true, true, true, true, false), (screen.TakesPriority, screen.TakesAssignee, screen.TakesDescription, screen.TakesLabels, screen.RequiresDescription));
        Assert.AreEqual("High Medium Low", string.Join(' ', screen.Priorities.Select(priority => priority.Name)));
        Assert.AreEqual(new JiraFieldValue("3", "Medium"), screen.DefaultPriority);
        Assert.IsEmpty(screen.Unsettable);
        Assert.IsNull(screen.Refuses("SOC", "Task", "High", assigns: true, describes: true));
    }

    [TestMethod]
    public void A_priority_is_found_by_its_name_whatever_its_case_and_a_missing_one_is_null()
    {
        JiraCreateScreen screen = Screen();

        Assert.AreEqual(new JiraFieldValue("2", "High"), screen.Priority(" hIGH "));
        Assert.IsNull(screen.Priority("Urgent"));
        Assert.IsEmpty(Screen(without: "priority").Priorities);
        Assert.IsNull(Screen(without: "priority").DefaultPriority);
    }

    // Each refusal by its code, in the order a person can do something about them.
    [TestMethod]
    [DataRow("labels", null, false, true, "jira.raise.no.labels")]
    [DataRow("priority", "High", false, true, "jira.raise.no.priority")]
    [DataRow(null, "Urgent", false, true, "jira.raise.priority.missing")]
    [DataRow("assignee", null, true, true, "jira.raise.no.assignee")]
    [DataRow("description", null, false, true, "jira.raise.no.description")]
    public void What_the_screen_does_not_take_is_refused_with_what_to_do(string? without, string? priority, bool assigns, bool describes, string code)
    {
        ConfigException? refused = Screen(without: without).Refuses("SOC", "Task", priority, assigns, describes);

        Assert.AreEqual((code, code + ".hint"), (refused?.Code, refused?.Hint?.Code));
    }

    [TestMethod]
    public void A_missing_priority_names_the_ones_there_are()
    {
        ConfigException? refused = Screen().Refuses("SOC", "Task", " Urgent ", assigns: false, describes: true);

        Assert.AreEqual("Task in SOC has no priority Urgent. Available priorities: High, Medium, Low.", refused?.What.ToString());
    }

    [TestMethod]
    public void A_required_field_a_runbook_cannot_set_is_named_and_comes_first()
    {
        JiraCreateScreen screen = Screen(new JiraField("customfield_10001", "Team", Required: true, HasDefault: false, "team", []), new JiraField("reporter", "Reporter", true, true, "user", []), new JiraField("customfield_7", string.Empty, true, false, "string", []));

        ConfigException? refused = screen.Refuses("SOC", "Incident", "Urgent", assigns: true, describes: true);

        Assert.AreEqual("Team customfield_7", string.Join(' ', screen.Unsettable));
        Assert.AreEqual("jira.raise.unsettable", refused?.Code);
        Assert.AreEqual("Incident in SOC requires Team, customfield_7, which a runbook can't set.", refused?.What.ToString());
    }

    [TestMethod]
    public void A_description_the_type_requires_is_refused_when_there_is_neither_text_nor_results()
    {
        JiraCreateScreen screen = Screen(without: "description", new JiraField("description", "Description", true, false, "string", []));

        Assert.IsTrue(screen.RequiresDescription);
        Assert.AreEqual("jira.raise.needs.description", screen.Refuses("SOC", "Task", null, false, describes: false)?.Code);
        Assert.IsNull(screen.Refuses("SOC", "Task", null, false, describes: true));
        Assert.IsNull(Screen().Refuses("SOC", "Task", null, false, describes: false));
    }

    // A priority or an assignee the type requires with no default must be set by the step.
    [TestMethod]
    [DataRow("priority", "Priority")]
    [DataRow("assignee", "Assignee")]
    public void A_priority_or_an_assignee_the_type_requires_must_be_set(string id, string name)
    {
        JiraCreateScreen screen = Screen(without: id, new JiraField(id, name, Required: true, HasDefault: false, id == "priority" ? "priority" : "user", Choices));

        ConfigException? refused = screen.Refuses("SOC", "Task", null, assigns: false, describes: true);

        Assert.AreEqual(("jira.raise.needs", "jira.raise.needs.hint"), (refused?.Code, refused?.Hint?.Code));
        Assert.AreEqual($"Task in SOC requires {name}.", refused?.What.ToString());
        Assert.IsNull(screen.Refuses("SOC", "Task", "High", assigns: true, describes: true));
    }

    [TestMethod]
    public void A_screen_with_no_fields_refuses_nothing_and_leaves_the_create_to_say_why() =>
        Assert.IsNull(new JiraCreateScreen([]).Refuses("OPS", "Task", "High", assigns: true, describes: false));

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraCreateScreen(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Screen().Priority(null!));
    }

    // The screen of a Task: what a runbook sets, a priority with a default, and a reporter Jira fills in.
    private static JiraCreateScreen Screen(string? without = null, params JiraField[] more)
    {
        JiraField[] fields =
        [
            new("summary", "Summary", true, false, "string", []),
            new("issuetype", "Issue Type", true, false, "issuetype", []),
            new("project", "Project", true, false, "project", []),
            new("description", "Description", false, false, "string", []),
            new("assignee", "Assignee", false, false, "user", []),
            new("labels", "Labels", false, false, "array", []),
            new("priority", "Priority", false, true, "priority", Choices) { Default = Choices[1] },
            new("reporter", "Reporter", true, true, "user", []),
        ];
        return new JiraCreateScreen([.. fields.Where(field => field.Id != without), .. more]);
    }

    private static JiraCreateScreen Screen(params JiraField[] more) => Screen(null, more);
}
