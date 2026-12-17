using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.DefenderForCloud;

[TestClass]
public sealed class RecommendationTests
{
    [TestMethod]
    public void An_assessment_says_what_it_is_about_from_its_own_id()
    {
        using JsonDocument json = JsonDocument.Parse("""
            {"id": "/subscriptions/s/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-01/providers/Microsoft.Security/assessments/a1",
             "name": "a1", "properties": {"displayName": "Install endpoint protection", "status": {"code": "Unhealthy", "description": "Not installed"}, "metadata": {"severity": "Low"}}}
            """);

        Recommendation found = Recommendation.Read(json.RootElement);

        Assert.AreEqual(
            ("/subscriptions/s/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-01", "vm-01", "Not installed", true, 2),
            (found.ResourceId, found.ResourceName, found.Cause, found.Unhealthy, found.Rank));
    }

    [TestMethod]
    public void An_assessment_with_little_said_reads_by_its_name_and_ranks_last()
    {
        using JsonDocument json = JsonDocument.Parse("""{"id": "odd", "name": "a2"}""");

        Recommendation found = Recommendation.Read(json.RootElement);

        Assert.AreEqual(("a2", string.Empty, string.Empty, false, 3), (found.Name, found.ResourceId, found.ResourceName, found.Unhealthy, found.Rank));
    }

    [TestMethod]
    [DataRow("High", 0)]
    [DataRow("medium", 1)]
    [DataRow("LOW", 2)]
    public void Severity_ranks_ignoring_case(string severity, int rank) =>
        Assert.AreEqual(rank, new Recommendation("i", "n", "Unhealthy", severity, "r", string.Empty).Rank);
}
