using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class HttpStepViewModelTests : IDisposable
{
    private static readonly HttpApi Cmdb = new("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo");
    private static readonly HttpApi Status = new("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null);

    private readonly FakeTransport transport = new();

    public void Dispose() => transport.Dispose();

    // A step just added takes the settings file's API when it names only one, as a person would have
    // to; with two, it waits to be told, and with none it says where to add one.
    [TestMethod]
    public void A_new_request_takes_the_only_api_and_otherwise_asks_for_one()
    {
        HttpStepViewModel alone = New(Cmdb);
        HttpStepViewModel two = New(Cmdb, Status);
        HttpStepViewModel none = New();

        Assert.AreEqual(("cmdb", "CMDB"), (alone.Api, alone.ApiField.Chosen?.Text));
        Assert.AreEqual(string.Empty, two.Api);
        Assert.AreEqual("CMDB Status", string.Join(' ', two.ApiField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual("https://cmdb.contoso.example/api/", two.ApiField.Choices[0].Detail);
        Assert.AreEqual(("No API selected", "Step 1: Select an API."), (two.Summary, two.Problem()));
        Assert.AreEqual("No APIs in the settings file. Add one under apis (see docs/settings.md).", none.ApiField.StatusText);
        Assert.AreEqual(("http", "HTTP request", "any"), (alone.Kind, alone.Block.Name, alone.Expect.Value));
    }

    // One read from a runbook keeps its API, even when this computer's settings file doesn't name
    // it: the box says so, and nothing is taken in its place.
    [TestMethod]
    public void A_request_read_from_a_runbook_keeps_its_api_and_says_when_the_settings_file_lacks_it()
    {
        HttpStepViewModel step = Read("""{"id":"changes","kind":"http","api":"itsm","path":"v1/changes"}""");

        step.Use(Lists(Cmdb));

        Assert.AreEqual(("itsm", "itsm"), (step.Api, step.ApiField.Chosen?.Text));
        Assert.AreEqual("Not in the settings file", step.ApiField.MissingText);
        Assert.IsNull(step.Problem(), "It is saved as it is: another computer may name it.");
    }

    // The path, the query's parameters as rows, where the list is, the fields shown and what it
    // expects, written as the file has them and read back the same.
    [TestMethod]
    public void A_request_is_written_as_the_card_has_it_and_read_back_the_same()
    {
        HttpStepViewModel step = New(Cmdb);
        step.Ask("Change review", [new RunInput("site", RunInputKind.Text)]);
        int changed = 0;
        step.Changed += (_, _) => changed++;

        step.Path = " v1/changes ";
        step.AddParameterCommand.Execute(null);
        step.Parameters[0].Name = "site";
        step.Parameters[0].Value = "{site}";
        step.AddParameterCommand.Execute(null);
        step.Parameters[1].Name = "date";
        step.Parameters[1].Value = "{date}";
        step.AddParameterCommand.Execute(null);
        step.Rows = "items";
        step.Columns = "id, device ,risk";
        step.Expect.Choices.Single(choice => choice.Value == "some").IsChosen = true;

        HttpStepSettings written = (HttpStepSettings)step.ToSettings([], "here");

        Assert.IsNull(step.Problem());
        Assert.AreEqual(("cmdb", "v1/changes", "items", ApiExpect.SomeRows), (written.Api, written.Path, written.Rows, written.Expect));
        Assert.AreEqual("site={site} date={date}", string.Join(' ', written.Query!.Select(parameter => $"{parameter.Key}={parameter.Value}")), "A parameter left empty isn't written.");
        Assert.AreEqual("id device risk", string.Join(' ', written.Columns!));
        Assert.AreEqual("GET v1/changes from CMDB · expects results", step.Summary);
        Assert.IsGreaterThanOrEqualTo(8, changed);

        HttpStepViewModel back = Assert.IsInstanceOfType<HttpStepViewModel>(BuilderStepViewModel.From(written));
        Assert.AreEqual(("v1/changes", "items", "id, device, risk", "some"), (back.Path, back.Rows, back.Columns, back.Expect.Value));
        Assert.AreEqual("site:{site}:1 date:{date}:2", string.Join(' ', back.Parameters.Select(parameter => $"{parameter.Name}:{parameter.Value}:{parameter.Number}")));

        HttpStepSettings plain = (HttpStepSettings)New(Cmdb).ToSettings([], "here");
        Assert.AreEqual((null, null, null, ApiExpect.Anything), (plain.Query, plain.Rows, plain.Columns, plain.Expect));
    }

    // Each parameter is numbered in its place, and a Remove button names it; no more than a request
    // can send are added.
    [TestMethod]
    public void Parameters_are_added_and_removed_up_to_as_many_as_a_request_sends()
    {
        HttpStepViewModel step = New(Cmdb);
        for (int added = 0; added < ApiTarget.MostParameters; added++)
        {
            step.AddParameterCommand.Execute(null);
        }

        Assert.IsFalse(step.AddParameterCommand.CanExecute(null));
        step.Parameters[1].Name = "site";
        Assert.AreEqual(("Remove parameter 1", "Remove site"), (step.Parameters[0].RemoveName, step.Parameters[1].RemoveName));

        step.RemoveParameterCommand.Execute(step.Parameters[0]);
        step.RemoveParameterCommand.Execute(null);

        Assert.AreEqual((ApiTarget.MostParameters - 1, 1, "site"), (step.Parameters.Count, step.Parameters[0].Number, step.Parameters[0].Said));
        Assert.IsTrue(step.AddParameterCommand.CanExecute(null));
        Assert.IsTrue(new HttpParameterViewModel().IsBlank && !new HttpParameterViewModel(value: "x").IsBlank);
    }

    // What stops a save, one at a time: a path out of the base URL, a parameter with no name, one
    // named for a secret or twice, a value on two lines, a placeholder the runbook doesn't have, a
    // note in the request, rows that can't be found and columns that can't be shown.
    [TestMethod]
    [DataRow("../admin", "", "", "", "", "Step 3: Path must be a path under the API's base URL", DisplayName = "a path out of the base URL")]
    [DataRow("v1/%2e%2e/admin", "", "", "", "", "Step 3: Path must be a path under the API's base URL", DisplayName = "a path out of the base URL, escaped")]
    [DataRow("https://contoso.example/v1", "", "", "", "", "Step 3: Path must be a path under the API's base URL", DisplayName = "an address for a path")]
    [DataRow("v1/{site}", "", "", "", "", "Step 3: Path uses {site}, which isn't an input of this runbook.", DisplayName = "a placeholder the runbook doesn't have")]
    [DataRow("v1/{handover}", "", "", "", "", "Step 3: Path can't use {handover}, which is a note.", DisplayName = "a note in the path")]
    [DataRow("v1", "", "LON", "", "", "Step 3: Query parameter 1 needs a name.", DisplayName = "a parameter with no name")]
    [DataRow("v1", "api_key", "k", "", "", "Step 3: Query parameter api_key can't be used.", DisplayName = "a parameter for a key")]
    [DataRow("v1", "site id", "LON", "", "", "Step 3: Query parameter site id can't be used.", DisplayName = "a parameter name with a space")]
    [DataRow("v1", "site", "LON\nNYC", "", "", "Step 3: The value of site must be one line", DisplayName = "a value of two lines")]
    [DataRow("v1", "q", "{handover}", "", "", "Step 3: Query parameters can't use {handover}, which is a note.", DisplayName = "a note in the query")]
    [DataRow("v1", "q", "{device}", "", "", "Step 3: Query parameters uses {device}, which isn't an input of this runbook.", DisplayName = "a placeholder in the query the runbook doesn't have")]
    [DataRow("v1", "", "", "data\titems", "", "Step 3: Rows must be one line", DisplayName = "rows with a tab")]
    [DataRow("v1", "", "", "", "id, id", "Step 3: Columns must be up to 12 field names", DisplayName = "a column twice")]
    [DataRow("v1", "", "", "", "a,b,c,d,e,f,g,h,i,j,k,l,m", "Step 3: Columns must be up to 12 field names", DisplayName = "13 columns")]
    public void A_request_that_could_go_elsewhere_or_carry_a_secret_or_a_note_says_why_it_cant_be_saved(string path, string name, string value, string rows, string columns, string said)
    {
        HttpStepViewModel step = New(Cmdb);
        step.Number = 3;
        step.Ask("Change review", [new RunInput("handover", RunInputKind.Note)]);
        step.Path = path;
        if (name.Length > 0 || value.Length > 0)
        {
            step.AddParameterCommand.Execute(null);
            (step.Parameters[0].Name, step.Parameters[0].Value) = (name, value);
        }

        (step.Rows, step.Columns) = (rows, columns);

        StringAssert.StartsWith(step.Problem(), said, StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_parameter_named_twice_or_a_path_left_empty_is_said()
    {
        HttpStepViewModel step = New(Cmdb);
        step.Number = 2;
        Assert.AreEqual("Step 2: Path must be a path under the API's base URL, such as v1/changes, without .., //, a backslash, ? or #.", step.Problem());

        step.Path = "v1";
        step.AddParameterCommand.Execute(null);
        step.AddParameterCommand.Execute(null);
        (step.Parameters[0].Name, step.Parameters[0].Value, step.Parameters[1].Name, step.Parameters[1].Value) = ("site", "LON", "site", "NYC");

        Assert.AreEqual("Step 2: Query parameter site is there twice.", step.Problem());
    }

    // The placeholders it can use are the runbook's inputs but its notes, and the day and the runbook's name.
    [TestMethod]
    public void The_placeholders_said_under_the_query_leave_out_the_runbooks_notes()
    {
        HttpStepViewModel step = New(Cmdb);
        List<string?> said = [];
        step.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        step.Ask("Change review", [new RunInput("site", RunInputKind.Text), new RunInput("handover", RunInputKind.Note)]);
        step.Ask("Change review", [new RunInput("site", RunInputKind.Text), new RunInput("handover", RunInputKind.Note)]);

        Assert.AreEqual("Placeholders: {site}, {date}, {runbook}", step.PlaceholdersText);
        Assert.AreEqual(1, said.Count(name => name == nameof(HttpStepViewModel.PlaceholdersText)), "Asked the same again, it says nothing.");
    }

    // A path with no API's words yet, and one with the API's name, as the card's heading says them.
    [TestMethod]
    public void Its_summary_names_the_request_and_the_api()
    {
        HttpStepViewModel step = New(Cmdb);

        Assert.AreEqual("GET from CMDB", step.Summary);

        step.Path = "v1/changes";
        Assert.AreEqual("GET v1/changes from CMDB", step.Summary);
    }

    private HttpStepViewModel New(params HttpApi[] apis)
    {
        HttpStepViewModel step = Assert.IsInstanceOfType<HttpStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("http"), "changes"));
        step.Number = 1;
        step.Use(Lists(apis));
        return step;
    }

    private static HttpStepViewModel Read(string written)
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[""" + written + "]}}")).Single();
        return Assert.IsInstanceOfType<HttpStepViewModel>(BuilderStepViewModel.From(runbook.Steps.Single()));
    }

    private BuilderLists Lists(params HttpApi[] apis) =>
        new(clock: new FakeTimeProvider()) { Apis = BuilderLists.ApisOf(new HttpApis(apis, transport, new MemorySecretStore(), new FakeTimeProvider(), "ldo-dotnet/test")) };
}
