using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunInputTests
{
    // What each kind takes, made plain: trimmed, a hash in lower case, an address and a number as
    // .NET writes them.
    [TestMethod]
    [DataRow(RunInputKind.Device, " lt-con-0142 ", "lt-con-0142")]
    [DataRow(RunInputKind.Device, "LT-CON-0142.contoso.example", "LT-CON-0142.contoso.example")]
    [DataRow(RunInputKind.User, "a.fraser@contoso.example", "a.fraser@contoso.example")]
    [DataRow(RunInputKind.User, "svc-backup", "svc-backup")]
    [DataRow(RunInputKind.User, "o'neill@contoso.example", "o'neill@contoso.example")]
    [DataRow(RunInputKind.Ip, "203.0.113.42", "203.0.113.42")]
    [DataRow(RunInputKind.Ip, "2001:DB8::1", "2001:db8::1")]
    [DataRow(RunInputKind.Incident, "0042", "42")]
    [DataRow(RunInputKind.Hash, "D41D8CD98F00B204E9800998ECF8427E", "d41d8cd98f00b204e9800998ecf8427e")]
    [DataRow(RunInputKind.Hash, "da39a3ee5e6b4b0d3255bfef95601890afd80709", "da39a3ee5e6b4b0d3255bfef95601890afd80709")]
    [DataRow(RunInputKind.Hash, "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
    [DataRow(RunInputKind.Text, "  invoice \"Q4\" ", "invoice \"Q4\"")]
    public void A_value_of_its_kind_is_taken_and_made_plain(RunInputKind kind, string typed, string plain) =>
        Assert.AreEqual(plain, new RunInput("value", kind).Check(typed));

    // Nothing, and what is not of its kind, are refused alike: the field says why.
    [TestMethod]
    [DataRow(RunInputKind.Device, "", DisplayName = "nothing")]
    [DataRow(RunInputKind.Device, "lt con 0142", DisplayName = "a device name with spaces")]
    [DataRow(RunInputKind.Device, "-lt-con", DisplayName = "a device name starting with a hyphen")]
    [DataRow(RunInputKind.Device, "lt-con\"; drop", DisplayName = "a device name with a quote")]
    [DataRow(RunInputKind.User, "a fraser", DisplayName = "a user with a space")]
    [DataRow(RunInputKind.User, "a@b@c", DisplayName = "a user with two domains")]
    [DataRow(RunInputKind.Ip, "203.0.113", DisplayName = "an address cut short")]
    [DataRow(RunInputKind.Ip, "42", DisplayName = "a bare number .NET would read as an address")]
    [DataRow(RunInputKind.Ip, "lt-con-0142", DisplayName = "a name for an address")]
    [DataRow(RunInputKind.Incident, "INC-42", DisplayName = "an incident with letters")]
    [DataRow(RunInputKind.Incident, "1234567890123", DisplayName = "an incident too long")]
    [DataRow(RunInputKind.Hash, "d41d8cd98f00b204", DisplayName = "a hash too short")]
    [DataRow(RunInputKind.Hash, "z41d8cd98f00b204e9800998ecf8427e", DisplayName = "a hash that is not hex")]
    [DataRow(RunInputKind.Text, "two\nlines", DisplayName = "text on two lines")]
    public void A_value_not_of_its_kind_is_refused(RunInputKind kind, string typed) =>
        Assert.IsNull(new RunInput("value", kind).Check(typed));

    [TestMethod]
    public void A_device_name_or_text_too_long_is_refused()
    {
        Assert.IsNull(new RunInput("device", RunInputKind.Device).Check(string.Join('.', Enumerable.Repeat(new string('a', 63), 4))));
        Assert.IsNull(new RunInput("words", RunInputKind.Text).Check(new string('a', 257)));
        Assert.IsNull(new RunInput("words", RunInputKind.Text).Check(null));
        Assert.AreEqual(new string('a', 256), new RunInput("words", RunInputKind.Text).Check(new string('a', 256)));
    }
}
