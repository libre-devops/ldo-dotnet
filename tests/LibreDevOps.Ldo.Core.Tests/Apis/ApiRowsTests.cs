using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class ApiRowsTests
{
    private const string Changes = """
        [
          {"id": "CHG-1042", "title": "Patch web01", "risk": 2, "approved": true, "owner": {"name": "Avery Quinn"}, "tags": ["web"], "closed": null},
          {"id": "CHG-1043", "title": "Rotate keys", "risk": 3, "approved": false, "owner": {"name": "SOC"}, "tags": [], "closed": "2026-12-20"}
        ]
        """;

    [TestMethod]
    public void A_list_of_objects_is_a_table_of_the_first_rows_own_values()
    {
        StepOutcome outcome = Read(Changes);

        Assert.AreEqual("id title risk approved closed", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("CHG-1042|Patch web01|2|true|", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("CHG-1043|Rotate keys|3|false|2026-12-20", string.Join('|', outcome.Table.Rows[1]));
        Assert.AreEqual(("apis.rows.many", "CMDB returned 2 rows."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.IsFalse(outcome.NeedsAttention);
        Assert.IsEmpty(outcome.Facts);
    }

    [TestMethod]
    public void The_rows_can_be_a_list_inside_the_answer_and_the_columns_named_paths_and_nested_values_are_compact_json()
    {
        StepOutcome outcome = Read($$"""{"data": {"items": {{Changes}}}, "total": 2}""", "data.items", ["id", "owner.name", "owner", "tags"]);

        Assert.AreEqual("id owner.name owner tags", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("""CHG-1042|Avery Quinn|{"name":"Avery Quinn"}|["web"]""", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("""CHG-1043|SOC|{"name":"SOC"}|[]""", string.Join('|', outcome.Table.Rows[1]));
    }

    [TestMethod]
    public void A_column_no_row_has_is_said()
    {
        StepOutcome outcome = Read(Changes, columns: ["id", "ownr"]);

        Assert.AreEqual("not found: ownr", Facts(outcome));
        Assert.AreEqual("CHG-1042|", string.Join('|', outcome.Table!.Rows[0]));
    }

    [TestMethod]
    public void An_answer_without_the_list_the_rows_name_is_a_settings_problem()
    {
        Assert.AreEqual("apis.no.list", Assert.ThrowsExactly<ConfigException>(() => Read("""{"data": {"items": {}}}""", "data.items")).Code);
        Assert.AreEqual("apis.no.list", Assert.ThrowsExactly<ConfigException>(() => Read("""{"data": []}""", "items")).Code);
        Assert.AreEqual("apis.no.list", Assert.ThrowsExactly<ConfigException>(() => Read("[]", "items")).Code);
    }

    [TestMethod]
    public void A_list_of_values_is_one_column()
    {
        StepOutcome outcome = Read("""["web01", "web02", 3, {"a": 1}]""");

        Assert.AreEqual(ApiRows.ValueColumn, outcome.Table!.Columns.Single());
        Assert.AreEqual("""web01 web02 3 {"a":1}""", string.Join(' ', outcome.Table.Rows.Select(row => row.Single())));
    }

    [TestMethod]
    public void An_empty_list_has_no_table_unless_its_columns_are_named()
    {
        StepOutcome none = Read("[]");
        StepOutcome named = Read("[]", columns: ["id"]);

        Assert.AreEqual(("apis.rows.none", true), (none.Summary.Code, none.Table is null));
        Assert.AreEqual(("id", 0), (named.Table!.Columns.Single(), named.Table.Rows.Count));
    }

    [TestMethod]
    public void A_first_row_of_more_than_twelve_values_gives_twelve_columns_and_one_of_only_objects_gives_those()
    {
        string wide = "[{" + string.Join(", ", Enumerable.Range(1, 15).Select(number => $"\"c{number}\": {number}")) + "}]";

        Assert.AreEqual(ApiRows.MostColumns, Read(wide).Table!.Columns.Count);
        Assert.AreEqual("owner tags", string.Join(' ', Read("""[{"owner": {"name": "SOC"}, "tags": ["a"]}]""").Table!.Columns));
    }

    [TestMethod]
    public void A_list_of_more_than_five_hundred_rows_shows_the_first_and_counts_them_all()
    {
        string many = "[" + string.Join(", ", Enumerable.Range(1, ApiRows.MostRows + 1).Select(number => $"{{\"id\": {number}}}")) + "]";

        StepOutcome outcome = Read(many);

        Assert.HasCount(ApiRows.MostRows, outcome.Table!.Rows);
        Assert.AreEqual("CMDB returned 501 rows.", outcome.Summary.ToString());
        Assert.AreEqual("showing: first 500 of 501 rows", Facts(outcome));
    }

    [TestMethod]
    public void One_object_is_its_fields_and_a_long_one_is_cut()
    {
        StepOutcome outcome = Read("""{"status": "ok", "version": 2.1, "checks": {"db": true}}""");
        string wide = "{" + string.Join(", ", Enumerable.Range(1, ApiRows.MostFields + 2).Select(number => $"\"f{number}\": {number}")) + "}";

        Assert.AreEqual(("apis.object", true), (outcome.Summary.Code, outcome.Table is null));
        Assert.AreEqual("""status: ok | version: 2.1 | checks: {"db":true}""", Facts(outcome));
        Assert.AreEqual("showing: first 30 of 32 fields", Facts(Read(wide)).Split(" | ")[^1]);
    }

    [TestMethod]
    [DataRow("\"ok\"", "ok")]
    [DataRow("42", "42")]
    [DataRow("true", "true")]
    [DataRow("null", "")]
    public void A_single_value_is_said_as_it_is(string json, string shown)
    {
        StepOutcome outcome = Read(json);

        Assert.AreEqual(("apis.scalar", "response: " + shown), (outcome.Summary.Code, Facts(outcome)));
    }

    [TestMethod]
    public void Text_that_is_not_json_is_shown_and_cut_when_long()
    {
        StepOutcome text = Raw("Service OK\nAll checks passed");
        string longer = new('a', ApiRows.MostText + 10);
        StepOutcome cut = Raw(longer);

        Assert.AreEqual(("apis.not.json", "response: Service OK\nAll checks passed"), (text.Summary.Code, Facts(text)));
        string shown = cut.Facts[0].Value;
        Assert.AreEqual((ApiRows.MostText, true), (shown.Length, shown.EndsWith("...", StringComparison.Ordinal)));
        Assert.AreEqual("showing: first 4000 of 4010 characters", $"{cut.Facts[1].Label}: {cut.Facts[1].Value}");
    }

    [TestMethod]
    public void Nothing_and_bytes_that_are_not_text_are_said_and_never_shown()
    {
        StepOutcome empty = Raw(" \r\n");
        StepOutcome binary = Respond([0x89, 0x50, 0x4E, 0x47, 0x00, 0x01]);

        Assert.AreEqual(("apis.empty", 0), (empty.Summary.Code, empty.Facts.Count));
        Assert.AreEqual(("CMDB returned 6 bytes that aren't text.", 0), (binary.Summary.ToString(), binary.Facts.Count));
    }

    [TestMethod]
    public void What_is_expected_decides_whether_someone_needs_to_look()
    {
        StepOutcome missing = Read("[]", expect: ApiExpect.SomeRows);
        StepOutcome found = Read(Changes, expect: ApiExpect.NoRows);
        StepOutcome one = Read("""[{"id": 1}]""", expect: ApiExpect.NoRows);
        StepOutcome some = Read(Changes, expect: ApiExpect.SomeRows);
        StepOutcome objectOnly = Read("""{"id": 1}""", expect: ApiExpect.SomeRows);

        Assert.AreEqual(("apis.rows.missing", true), (missing.Summary.Code, missing.NeedsAttention));
        Assert.AreEqual(("apis.rows.unexpected", true), (found.Summary.Code, found.NeedsAttention));
        Assert.AreEqual(("apis.row.unexpected", true), (one.Summary.Code, one.NeedsAttention));
        Assert.AreEqual(("apis.rows.many", false), (some.Summary.Code, some.NeedsAttention));
        Assert.AreEqual(("apis.object", true), (objectOnly.Summary.Code, objectOnly.NeedsAttention));
        Assert.AreEqual("expected: at least one row (warning if none found)", Facts(missing));
    }

    [TestMethod]
    public void A_long_value_is_cut_in_its_cell_never_between_the_halves_of_a_character()
    {
        string emoji = new string('a', ApiRows.LongestCell - 4) + "\U0001F600" + new string('b', 10);

        string cell = ApiRows.Cell(JsonDocument.Parse("\"" + JsonEncodedText.Encode(emoji) + "\"").RootElement);

        Assert.IsTrue(cell.EndsWith("...", StringComparison.Ordinal));
        Assert.IsLessThanOrEqualTo(ApiRows.LongestCell, cell.Length);
        Assert.IsFalse(char.IsHighSurrogate(cell[^4]));
    }

    [TestMethod]
    public void A_path_finds_a_name_with_dots_as_written_before_it_looks_inside()
    {
        JsonElement item = JsonDocument.Parse("""{"a.b": 1, "a": {"b": 2}}""").RootElement;

        Assert.AreEqual(1, ApiRows.Find(item, "a.b").GetInt32());
        Assert.AreEqual(JsonValueKind.Undefined, ApiRows.Find(item, "a.c").ValueKind);
    }

    private static StepOutcome Read(string json, string? rows = null, IReadOnlyList<string>? columns = null, ApiExpect expect = ApiExpect.Anything) =>
        ApiRows.Read("CMDB", new ApiResponse(200, JsonDocument.Parse(json).RootElement.Clone(), null, json.Length), rows, columns, expect);

    private static StepOutcome Raw(string text) => Respond(Encoding.UTF8.GetBytes(text));

    private static StepOutcome Respond(byte[] bytes) =>
        ApiRows.Read("CMDB", new ApiResponse(200, JsonDocument.Parse("{}").RootElement.Clone(), null, bytes.Length) { Raw = bytes }, null, null, ApiExpect.Anything);

    private static string Facts(StepOutcome outcome) => string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}"));
}
