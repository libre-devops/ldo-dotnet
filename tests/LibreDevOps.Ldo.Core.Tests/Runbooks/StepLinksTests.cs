using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepLinksTests
{
    [TestMethod]
    [DataRow("https://security.microsoft.com/incidents/7?tid=00000000-0000-0000-0000-000000000001", true)]
    [DataRow("https://contoso-demo.atlassian.net/browse/OPS-123", true)]
    [DataRow("http://security.microsoft.com/incidents/7", false)]
    [DataRow("https://avery.quinn:hunter2@contoso-demo.atlassian.net/browse/OPS-123", false)]
    [DataRow("https://avery.quinn@contoso-demo.atlassian.net/browse/OPS-123", false)]
    [DataRow("file:///C:/Windows/System32/calc.exe", false)]
    [DataRow("javascript:alert(1)", false)]
    [DataRow("ms-settings:privacy", false)]
    public void Only_an_absolute_https_address_with_no_user_name_or_password_is_safe(string address, bool safe) =>
        Assert.AreEqual(safe, StepLinks.IsSafe(new Uri(address)));

    [TestMethod]
    public void A_relative_address_is_never_safe_and_none_at_all_is_a_mistake()
    {
        Assert.IsFalse(StepLinks.IsSafe(new Uri("/browse/OPS-123", UriKind.Relative)));
        Assert.ThrowsExactly<ArgumentNullException>(() => StepLinks.IsSafe(null!));
    }

    [TestMethod]
    public void Checked_passes_a_safe_address_or_none_and_refuses_any_other_naming_where_it_came_in()
    {
        Uri issue = new("https://contoso-demo.atlassian.net/browse/OPS-123");

        Assert.AreSame(issue, StepLinks.Checked(issue, "link"));
        Assert.IsNull(StepLinks.Checked(null, "link"));
        Assert.AreEqual("link", Assert.ThrowsExactly<ArgumentException>(() => StepLinks.Checked(new Uri("http://contoso-demo.atlassian.net/browse/OPS-123"), "link")).ParamName);
    }
}
