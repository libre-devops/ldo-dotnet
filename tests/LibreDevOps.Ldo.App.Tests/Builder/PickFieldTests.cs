using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class PickFieldTests
{
    private static readonly PickWords Words = new(AppTexts.BuilderPickProjectMissing, AppTexts.BuilderPickProjectsNone, AppTexts.BuilderPickNoJira);

    private string held = string.Empty;

    [TestMethod]
    public void Without_a_list_it_offers_the_apps_own_choices_and_the_value_held_and_says_there_is_no_list()
    {
        held = "SOC";
        PickField field = Field([new PickOption(string.Empty, "None", string.Empty)]);

        Assert.AreEqual(("None|SOC", false), (string.Join('|', field.Choices.Select(choice => choice.Text)), field.HasList));
        Assert.AreEqual(("SOC", string.Empty), (field.Chosen!.Value, field.Chosen.Detail));
        Assert.AreEqual(("Add a Jira site in Settings to load this list.", true), (field.StatusText, field.HasStatus));
        Assert.AreEqual(("BuilderJiraProject", "Project"), (field.AutomationId, field.Label));
    }

    [TestMethod]
    public async Task With_a_list_read_it_offers_the_list_and_a_pick_is_taken_into_the_step()
    {
        PickList list = Projects(new PickOption("OPS", "OPS", "IT Operations"), new PickOption("SOC", "SOC", "Security Operations"));
        PickField field = Field([]);
        field.List = list;
        await list.WantAsync();

        Assert.AreEqual(("OPS|SOC", null, string.Empty), (string.Join('|', field.Choices.Select(choice => choice.Value)), field.Chosen, field.StatusText));

        field.Chosen = field.Choices[1];
        field.Chosen = null;

        Assert.AreEqual(("SOC", "SOC"), (held, field.Chosen!.Value));
        field.Chosen = field.Choices[1];
        Assert.AreEqual("SOC", held);
    }

    [TestMethod]
    public async Task A_value_held_that_the_list_lacks_is_kept_and_marked_once_the_list_is_read()
    {
        held = "OLD";
        TaskCompletionSource<PickRead> answer = new();
        PickList list = new(_ => answer.Task);
        PickField field = Field([]);
        List<string> said = [];
        field.PropertyChanged += (_, e) => said.Add(e.PropertyName!);

        field.List = list;

        Assert.AreEqual(("OLD", string.Empty, "Loading..."), (field.Chosen!.Value, field.Chosen.Detail, field.StatusText));
        answer.SetResult(new PickRead([new PickOption("SOC", "SOC", "Security Operations")]));
        await list.WantAsync();

        Assert.AreEqual(("SOC|OLD", "Not found in Jira"), (string.Join('|', field.Choices.Select(choice => choice.Value)), field.Chosen!.Detail));
        Assert.Contains(nameof(PickField.StatusText), said);
    }

    [TestMethod]
    public async Task An_empty_list_says_so_and_a_field_given_no_list_again_says_there_is_none()
    {
        PickList list = Projects();
        PickField field = Field([]);
        field.List = list;
        await list.WantAsync();

        Assert.AreEqual("No Jira projects found.", field.StatusText);

        field.List = null;
        field.List = null;

        Assert.AreEqual(("Add a Jira site in Settings to load this list.", false), (field.StatusText, field.HasList));
        await list.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual("Add a Jira site in Settings to load this list.", field.StatusText);
    }

    [TestMethod]
    public void On_a_list_the_app_knows_it_offers_no_refresh_and_marks_a_value_the_list_lacks_at_once()
    {
        held = "OLD";
        PickField field = Field([]);
        Assert.IsFalse(field.CanRefresh, "No list, nothing to refresh.");
        List<string?> said = [];
        field.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        field.List = PickList.Known([new PickOption("SOC", "SOC", "Security Operations")]);

        Assert.AreEqual((true, false), (field.HasList, field.CanRefresh));
        Assert.Contains(nameof(PickField.CanRefresh), said);
        Assert.AreEqual(("SOC|OLD", "Not found in Jira", string.Empty), (string.Join('|', field.Choices.Select(choice => choice.Value)), field.Chosen!.Detail, field.StatusText));

        field.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));

        Assert.IsTrue(field.CanRefresh, "A list read from a service can be read again.");
    }

    private static PickList Projects(params PickOption[] options) => new(_ => Task.FromResult(new PickRead(options)));

    private PickField Field(IReadOnlyList<PickOption> offered) => new(
        "BuilderJiraProject",
        "Project",
        offered,
        option => option.Value == held,
        () => held,
        option => held = option.Value,
        Words);
}
