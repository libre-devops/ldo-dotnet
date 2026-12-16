using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Yaml;

namespace LibreDevOps.Ldo.Core.Tests.Yaml;

[TestClass]
public sealed class YamlTextTests
{
    private static readonly JsonArray Cases = (JsonArray)JsonNode.Parse(Read("yaml-cases.json"))!;

    public static IEnumerable<object[]> Named => Cases.Select(item => new object[] { (string)item!["name"]! });

    [TestMethod]
    [DynamicData(nameof(Named))]
    public void It_writes_what_ldo_cli_writes(string name)
    {
        JsonNode found = Cases.Single(item => (string)item!["name"]! == name)!;
        int indent = found["indent"] is { } given ? (int)given : 2;

        string written = YamlText.Write(found["input"]?.DeepClone(), indent);

        Assert.AreEqual((string)found["yaml"]!, written);
    }

    [TestMethod]
    public void A_lone_surrogate_is_escaped_and_a_pair_kept()
    {
        Assert.AreEqual("\"a\\ud800b\"", YamlText.Quoted("a\ud800b"));
        Assert.AreEqual("\"rocket \U0001F680\"", YamlText.Quoted("rocket \U0001F680"));
        Assert.AreEqual("null\n", YamlText.Write(null));
        Assert.AreEqual("- null\n", YamlText.Write(new JsonArray((JsonNode?)null)));
    }

    private static string Read(string name)
    {
        using Stream stream = typeof(YamlTextTests).Assembly.GetManifestResourceStream(name)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }
}
