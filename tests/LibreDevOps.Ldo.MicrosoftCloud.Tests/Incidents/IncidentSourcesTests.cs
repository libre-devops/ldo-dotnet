using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentSourcesTests
{
    // A runbook file names each service by ldo's own word, which leads to Graph's serviceSource
    // value, a different one for each word, and the portal's short name for the app to show.
    [TestMethod]
    public void Each_service_has_a_word_a_runbook_file_names_it_by_that_leads_to_graphs_value()
    {
        Assert.AreEqual(
            "endpoint identity cloud-apps office xdr entra app-governance dlp cloud sentinel insider-risk",
            string.Join(' ', IncidentSources.FileWords));
        List<string> sources = [.. IncidentSources.FileWords.Select(word => IncidentSources.FromWord(word)!)];
        foreach (string source in sources)
        {
            Assert.AreNotEqual(source, IncidentSources.Name(source));
        }

        Assert.HasCount(sources.Count, sources.Distinct(StringComparer.Ordinal));
        Assert.AreEqual(("microsoftSentinel", "Sentinel"), (IncidentSources.FromWord("sentinel"), IncidentSources.Name("microsoftSentinel")));
        Assert.AreEqual((null, null), (IncidentSources.FromWord("Sentinel"), IncidentSources.FromWord("microsoftSentinel")));
    }
}
