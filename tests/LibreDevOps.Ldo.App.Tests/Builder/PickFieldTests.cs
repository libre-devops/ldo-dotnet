using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class PickFieldTests
{
    private static readonly PickWords Words = new(AppTexts.BuilderPickProjectMissing, AppTexts.BuilderPickProjectsNone, AppTexts.BuilderPickNoJira, AppTexts.BuilderPickProjectPrompt);

    private string held = string.Empty;

    [TestMethod]
    public void Without_a_list_it_offers_the_apps_own_choices_and_the_value_held_and_says_there_is_no_list()
    {
        held = "SOC";
        PickField field = Field([new PickOption(string.Empty, "None", string.Empty)]);

        Assert.AreEqual(("None|SOC", false), (string.Join('|', field.Choices.Select(choice => choice.Text)), field.HasList));
        Assert.AreEqual(("SOC", string.Empty), (field.Chosen!.Value, field.Chosen.Detail));
        Assert.AreEqual(("Add a Jira site in Settings to load this list.", true), (field.StatusText, field.HasStatus));
        Assert.AreEqual(("BuilderJiraProject", "Project", "Refresh Project"), (field.AutomationId, field.Label, field.RefreshName));
    }

    [TestMethod]
    public void An_empty_box_says_what_to_pick_until_something_is()
    {
        PickField field = Field([]);
        List<string?> said = [];
        field.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        Assert.AreEqual((true, "Select a project"), (field.ShowsPrompt, field.Prompt));

        held = "SOC";
        field.Refresh();

        Assert.IsFalse(field.ShowsPrompt);
        Assert.Contains(nameof(PickField.ShowsPrompt), said);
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
        Assert.AreEqual((true, "Not found in Jira"), (field.IsMissing, field.MissingText));
        Assert.Contains(nameof(PickField.StatusText), said);
        Assert.Contains(nameof(PickField.IsMissing), said);
    }

    // The Azure roles could not be read, say: a role kept may be one of them, so nothing says it is missing.
    [TestMethod]
    public async Task A_value_held_is_not_said_to_be_missing_from_a_list_read_only_in_part()
    {
        held = "OLD";
        string? warning = "Couldn't load Azure roles: denied.";
        PickList list = new(_ => Task.FromResult(new PickRead([new PickOption("SOC", "SOC", "Security Operations")], warning)));
        PickField field = Field([]);
        field.List = list;
        await list.WantAsync();

        Assert.AreEqual(("SOC|OLD", string.Empty, false, string.Empty), (string.Join('|', field.Choices.Select(choice => choice.Value)), field.Chosen!.Detail, field.IsMissing, field.MissingText));
        Assert.AreEqual("Couldn't load Azure roles: denied.", field.StatusText);

        warning = null;
        await list.AgainAsync();

        Assert.AreEqual(("Not found in Jira", true), (field.Chosen!.Detail, field.IsMissing));
    }

    // The list is the open profile's. Of a runbook that runs on another, it says so and judges nothing.
    [TestMethod]
    public async Task A_list_read_from_another_profile_than_the_runbooks_says_so_and_marks_nothing_missing()
    {
        held = "OLD";
        PickList list = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        PickField field = Field([]);
        field.List = list;
        await list.WantAsync();
        Assert.IsTrue(field.IsMissing);
        List<string?> said = [];
        field.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        field.Elsewhere = "Read from soc. This runbook runs on lab.";
        int after = said.Count;
        field.Elsewhere = "Read from soc. This runbook runs on lab.";

        Assert.AreEqual((false, string.Empty, "Read from soc. This runbook runs on lab.", after), (field.IsMissing, field.Chosen!.Detail, field.StatusText, said.Count));
        Assert.Contains(nameof(PickField.IsMissing), said);

        PickField empty = Field([]);
        empty.Elsewhere = "Read from soc. This runbook runs on lab.";
        empty.List = Projects();
        await empty.List.WantAsync();

        Assert.AreEqual("No Jira projects found. Read from soc. This runbook runs on lab.", empty.StatusText);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => empty.Elsewhere = null!);
    }

    // A person with one eligible role, or one Jira project, has nothing to choose between.
    [TestMethod]
    public async Task A_field_that_takes_the_only_one_takes_it_when_its_list_has_just_the_one_and_it_holds_nothing()
    {
        PickField field = Field([]);
        field.TakesTheOnlyOne = true;
        int read = 0;
        field.ListRead += (_, _) => read++;
        field.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        await field.List.WantAsync();

        Assert.AreEqual(("SOC", "SOC", 1, false), (held, field.Chosen!.Value, read, field.ShowsPrompt));

        // Given a list read already, it takes from it at once.
        held = string.Empty;
        PickField late = Field([]);
        late.TakesTheOnlyOne = true;
        late.List = field.List;

        Assert.AreEqual("SOC", held);
    }

    [TestMethod]
    public async Task Nothing_is_taken_when_there_is_a_choice_to_make_or_nobody_has_looked()
    {
        // Two to choose between.
        PickField two = Field([]);
        two.TakesTheOnlyOne = true;
        two.List = Projects(new PickOption("OPS", "OPS", "IT Operations"), new PickOption("SOC", "SOC", "Security Operations"));
        await two.List.WantAsync();
        Assert.AreEqual(string.Empty, held);

        // A step read from a runbook does not ask for it.
        PickField written = Field([]);
        written.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        await written.List.WantAsync();
        Assert.AreEqual(string.Empty, held);

        // The list is another profile's.
        PickField elsewhere = Field([]);
        elsewhere.TakesTheOnlyOne = true;
        elsewhere.Elsewhere = "Read from soc. This runbook runs on lab.";
        elsewhere.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        await elsewhere.List.WantAsync();
        Assert.AreEqual(string.Empty, held);

        // Only part of the list was read: there may be more to choose between.
        PickField part = Field([]);
        part.TakesTheOnlyOne = true;
        part.List = new PickList(_ => Task.FromResult(new PickRead([new PickOption("SOC", "SOC", "Security Operations")], "Couldn't load Azure roles: denied.")));
        await part.List.WantAsync();
        Assert.AreEqual(string.Empty, held);

        // The app offers a choice of its own, which is the one it holds.
        PickField offered = Field([new PickOption(string.Empty, "None", string.Empty)]);
        offered.TakesTheOnlyOne = true;
        offered.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        await offered.List.WantAsync();
        Assert.AreEqual((string.Empty, "None"), (held, offered.Chosen!.Text));

        // It holds a value already.
        held = "OPS";
        PickField holding = Field([]);
        holding.TakesTheOnlyOne = true;
        holding.List = Projects(new PickOption("SOC", "SOC", "Security Operations"));
        await holding.List.WantAsync();
        Assert.AreEqual("OPS", held);
    }

    [TestMethod]
    public void What_the_app_offers_and_what_it_says_of_its_list_can_change()
    {
        PickField field = Field([new PickOption(string.Empty, "None", string.Empty)]);

        field.Offer([new PickOption(string.Empty, "Profile default", "law-soc")]);

        Assert.AreEqual(("Profile default", "law-soc"), (field.Chosen!.Text, field.Chosen.Detail));

        field.Offer([]);
        field.Words = Words with { NoList = AppTexts.BuilderPickTypesNoProject };

        Assert.AreEqual((null, "Select a project first."), (field.Chosen, field.StatusText));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => field.Offer(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => field.Words = null!);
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
