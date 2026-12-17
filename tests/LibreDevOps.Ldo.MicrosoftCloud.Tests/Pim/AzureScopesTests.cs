using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class AzureScopesTests
{
    [TestMethod]
    [DataRow("/subscriptions/CCCCCCCC-0000-0000-0000-000000000001", "/subscriptions/CCCCCCCC-0000-0000-0000-000000000001")]
    [DataRow(" subscriptions/cccccccc-0000-0000-0000-000000000001/resourceGroups/rg-app/ ", "/subscriptions/cccccccc-0000-0000-0000-000000000001/resourceGroups/rg-app")]
    [DataRow("/providers/Microsoft.Management/managementGroups/mg-contoso", "/providers/Microsoft.Management/managementGroups/mg-contoso")]
    [DataRow("providers/microsoft.management/managementgroups/mg-contoso", "/providers/microsoft.management/managementgroups/mg-contoso")]
    public void A_subscription_what_is_under_one_and_a_management_group_are_scopes(string scope, string checkedScope) =>
        Assert.AreEqual(checkedScope, AzureScopes.Check(scope));

    [TestMethod]
    [DataRow("sub-contoso-platform-prod")]
    [DataRow("/providers/Microsoft.Web/sites/app1")]
    [DataRow("/providers/Microsoft.Management/managementGroups/mg/more")]
    [DataRow("/subscriptions/not-a-guid")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000001/../x")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000001//x")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000001/rg x")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000001/rg%2Fx")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000001/rg?x")]
    [DataRow("")]
    public void Anything_else_is_refused_with_what_a_scope_looks_like(string scope)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => AzureScopes.Check(scope));

        Assert.AreEqual($"'{scope}' isn't a valid Azure scope.", error.Message);
        Assert.IsNotNull(error.Hint);
    }
}
