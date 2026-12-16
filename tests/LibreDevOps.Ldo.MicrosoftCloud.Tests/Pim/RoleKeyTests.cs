using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class RoleKeyTests
{
    [TestMethod]
    public void One_azure_role_read_under_two_scopes_is_one_key()
    {
        RoleKey atRoot = RoleKey.Of(PimArea.Azure, "/providers/Microsoft.Authorization/roleDefinitions/FFFFFFFF-0000-0000-0000-000000000001", "/subscriptions/C1");
        RoleKey atSubscription = RoleKey.Of(PimArea.Azure, " /subscriptions/c1/providers/microsoft.authorization/roledefinitions/ffffffff-0000-0000-0000-000000000001/ ", "/subscriptions/c1 ");

        Assert.AreEqual(atRoot, atSubscription);
        Assert.AreEqual("azure|ffffffff-0000-0000-0000-000000000001|/subscriptions/c1", atRoot.ToString());
    }

    [TestMethod]
    public void An_entra_role_with_no_scope_covers_the_whole_directory() =>
        Assert.AreEqual(RoleKey.Of(PimArea.Entra, "D1", "/"), RoleKey.Of(PimArea.Entra, "d1", ""));

    [TestMethod]
    public void A_groups_access_is_compared_exactly_but_its_id_is_not()
    {
        Assert.AreEqual(RoleKey.Of(PimArea.Groups, "member", "EEEE"), RoleKey.Of(PimArea.Groups, "member", "eeee"));
        Assert.AreNotEqual(RoleKey.Of(PimArea.Groups, "member", "eeee"), RoleKey.Of(PimArea.Groups, "Member", "eeee"));
    }

    [TestMethod]
    public void Keys_of_two_areas_differ() =>
        Assert.AreNotEqual(RoleKey.Of(PimArea.Entra, "x", "/"), RoleKey.Of(PimArea.Groups, "x", "/"));
}
