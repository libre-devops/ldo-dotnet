using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraAskTests
{
    [TestMethod]
    public void An_ask_for_nothing_is_refused() =>
        Assert.AreEqual("jira.ask.nothing", new JiraAsk().Problem()?.Code);

    [TestMethod]
    public void Each_part_alone_is_something_to_ask()
    {
        Assert.IsNull(new JiraAsk { AssigneeIsMe = true }.Problem());
        Assert.IsNull(new JiraAsk { Assignee = string.Empty }.Problem());
        Assert.IsNull(new JiraAsk { Assignee = "sam" }.Problem());
        Assert.IsNull(new JiraAsk { Status = "Done", Via = "Approve" }.Problem());
        Assert.IsNull(new JiraAsk { AddLabels = ["a"] }.Problem());
        Assert.IsNull(new JiraAsk { RemoveLabels = ["a"] }.Problem());
        Assert.IsNull(new JiraAsk { Comment = "Seen.\n\tChecked." }.Problem());
    }

    [TestMethod]
    [DataRow("jira.ask.two.assignees")]
    public void An_issue_goes_to_one_person(string code) =>
        Assert.AreEqual(code, new JiraAsk { AssigneeIsMe = true, Assignee = "sam" }.Problem()?.Code);

    [TestMethod]
    public void Text_with_a_control_character_or_nothing_in_it_is_refused_part_by_part()
    {
        Assert.AreEqual("jira.ask.person", new JiraAsk { Assignee = "sam\n" }.Problem()?.Code);
        Assert.AreEqual("jira.ask.via.alone", new JiraAsk { Via = "Approve" }.Problem()?.Code);
        Assert.AreEqual("jira.ask.status", new JiraAsk { Status = "  " }.Problem()?.Code);
        Assert.AreEqual("jira.ask.status", new JiraAsk { Status = "Do\u0000ne" }.Problem()?.Code);
        Assert.AreEqual("jira.ask.via", new JiraAsk { Status = "Done", Via = " " }.Problem()?.Code);
        Assert.AreEqual("jira.ask.via", new JiraAsk { Status = "Done", Via = "App\rrove" }.Problem()?.Code);
        Assert.AreEqual("jira.comment.empty", new JiraAsk { Comment = " \n " }.Problem()?.Code);
        Assert.AreEqual("jira.comment.control", new JiraAsk { Comment = "a\u0007b" }.Problem()?.Code);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("two words")]
    [DataRow("bell\u0007")]
    public void A_label_is_one_word(string label)
    {
        Assert.AreEqual("jira.ask.label", new JiraAsk { AddLabels = [label] }.Problem()?.Code);
        Assert.AreEqual("jira.ask.label", new JiraAsk { RemoveLabels = [label] }.Problem()?.Code);
    }

    [TestMethod]
    public void A_label_is_255_characters_at_most()
    {
        Assert.IsNull(new JiraAsk { AddLabels = [new string('a', 255)] }.Problem());
        Assert.AreEqual("jira.ask.label", new JiraAsk { AddLabels = [new string('a', 256)] }.Problem()?.Code);
    }

    [TestMethod]
    public void A_label_cannot_be_both_added_and_taken_away_and_capitals_count()
    {
        Assert.AreEqual("A label cannot be both added and taken away: b.", new JiraAsk { AddLabels = ["a", " b"], RemoveLabels = ["b ", "c"] }.Problem()?.ToString());
        Assert.IsNull(new JiraAsk { AddLabels = ["B"], RemoveLabels = ["b"] }.Problem());
    }
}
