using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class WorkspaceRefTests
{
    private const string ResourceId = "/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg-soc-uks(prod)/providers/Microsoft.OperationalInsights/workspaces/law-soc-uks";

    [TestMethod]
    public void A_workspace_id_is_told_by_its_guid_and_kept_in_lower_case() => Assert.AreEqual(new WorkspaceRef(WorkspaceNaming.WorkspaceId, "aaaaaaaa-0000-0000-0000-00000000a00f"), WorkspaceRef.Parse(" AAAAAAAA-0000-0000-0000-00000000A00F "));

    [TestMethod]
    public void A_resource_id_is_told_by_its_slash_and_kept_as_given()
    {
        WorkspaceRef named = WorkspaceRef.Parse(ResourceId.Replace("Microsoft.OperationalInsights", "microsoft.operationalinsights", StringComparison.Ordinal) + "\n");

        Assert.AreEqual(WorkspaceNaming.ResourceId, named.Kind);
        Assert.EndsWith("/workspaces/law-soc-uks", named.Value);
        Assert.AreEqual(named.Value, named.ToString());
    }

    [TestMethod]
    public void A_name_is_letters_digits_and_hyphens() => Assert.AreEqual(new WorkspaceRef(WorkspaceNaming.Name, "law-soc-uks"), WorkspaceRef.Parse("law-soc-uks"));

    [TestMethod]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv-soc", "is a resource ID, but not for a Log Analytics workspace")]
    [DataRow("/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/law?x=1", "is a resource ID, but not for a Log Analytics workspace")]
    [DataRow("law soc", "isn't a valid Log Analytics Workspace ID, resource ID or workspace name")]
    [DataRow("law'soc", "isn't a valid Log Analytics Workspace ID, resource ID or workspace name")]
    [DataRow("-law", "isn't a valid Log Analytics Workspace ID, resource ID or workspace name")]
    [DataRow("abc", "isn't a valid Log Analytics Workspace ID, resource ID or workspace name")]
    public void Anything_else_is_refused_saying_how_a_workspace_can_be_named(string text, string why)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => WorkspaceRef.Parse(text));

        Assert.Contains(why, error.Message);
        Assert.StartsWith("Use the Workspace ID", error.Hint!.ToString());
    }

    [TestMethod]
    public void It_needs_text() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => WorkspaceRef.Parse(null!));
}
