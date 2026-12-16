using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Kql;

[TestClass]
public sealed class KqlFilterTests
{
    [TestMethod]
    [DataRow("DeviceName", "String", "LT-CON-0001", true, @"| where DeviceName == ""LT-CON-0001""")]
    [DataRow("DeviceName", "String", "LT-CON-0001", false, @"| where DeviceName != ""LT-CON-0001""")]
    [DataRow("Logons", "Int64", "41", true, "| where Logons == 41")]
    [DataRow("Score", "Double", "-0.75", true, "| where Score == -0.75")]
    [DataRow("Logons", "Int64", "1e5", true, @"| where tostring(Logons) == ""1e5""")]
    [DataRow("Timestamp", "DateTime", "2026-12-16T08:44:00Z", true, "| where Timestamp == datetime(2026-12-16T08:44:00.0000000Z)")]
    [DataRow("Timestamp", "DateTime", "2026-12-16T08:44:00.1234567Z", false, "| where Timestamp != datetime(2026-12-16T08:44:00.1234567Z)")]
    [DataRow("Timestamp", "DateTime", "not a time", true, @"| where tostring(Timestamp) == ""not a time""")]
    [DataRow("IsLocalAdmin", "Boolean", "true", true, "| where IsLocalAdmin == true")]
    [DataRow("IsLocalAdmin", "Boolean", "False", true, "| where IsLocalAdmin == false")]
    [DataRow("AdditionalFields", "Object", @"{""a"":1}", true, @"| where tostring(AdditionalFields) == ""{\""a\"":1}""")]
    [DataRow("ReportId", null, "42", true, @"| where tostring(ReportId) == ""42""")]
    [DataRow("FolderPath", "String", @"C:\Windows\Temp", true, @"| where FolderPath == ""C:\\Windows\\Temp""")]
    [DataRow("ProcessCommandLine", "String", "a\tb\r\nc", true, @"| where ProcessCommandLine == ""a\tb\r\nc""")]
    [DataRow("AccountName", "String", "", true, "| where isempty(AccountName)")]
    [DataRow("AccountName", "String", "", false, "| where isnotempty(AccountName)")]
    [DataRow("Initiating Process", "String", "x", true, @"| where ['Initiating Process'] == ""x""")]
    [DataRow("where", "String", "x", true, @"| where ['where'] == ""x""")]
    [DataRow("1day", "String", "x", true, @"| where ['1day'] == ""x""")]
    public void A_value_is_written_as_a_literal_of_its_columns_type_or_compared_as_text(string column, string? type, string value, bool keep, string line) =>
        Assert.AreEqual(line, KqlFilter.Where(column, type, value, keep));

    [TestMethod]
    [DataRow("Name']", "x")]
    [DataRow("Na\"me", "x")]
    [DataRow("", "x")]
    [DataRow("Name", "bell\u0007")]
    [DataRow("Name", "nul\0")]
    public void A_name_or_value_that_cannot_be_written_safely_gives_no_line(string column, string value)
    {
        Assert.IsNull(KqlFilter.Where(column, "String", value, keep: true));
        Assert.IsNull(KqlFilter.Where(column, null, value, keep: false));
    }

    [TestMethod]
    public void A_quoted_string_escapes_backslashes_quotes_and_line_breaks_and_refuses_other_control_characters()
    {
        Assert.AreEqual(@"""say \""hi\"" \\ now""", KqlFilter.Quoted(@"say ""hi"" \ now"));
        Assert.AreEqual("\"\u00e9\u00a0\"", KqlFilter.Quoted("\u00e9\u00a0"));
        Assert.IsNull(KqlFilter.Quoted("\u001b[31m"));
        Assert.ThrowsExactly<ArgumentNullException>(() => KqlFilter.Where(null!, null, "x", true));
        Assert.ThrowsExactly<ArgumentNullException>(() => KqlFilter.Quoted(null!));
    }
}
