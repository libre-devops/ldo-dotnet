using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class StepFactViewModelTests
{
    private static readonly TextEntry Label = new("test.fact.label", "query");

    [TestMethod]
    public void It_shows_a_facts_label_and_value_and_whether_it_is_code()
    {
        StepFactViewModel code = new(new StepFact(Label.With(), "Devices | take 1", IsCode: true));
        StepFactViewModel plain = new(new StepFact(Label.With(), "SOC"));

        Assert.AreEqual("query", code.Label);
        Assert.AreEqual("Devices | take 1", code.Value);
        Assert.IsTrue(code.IsCode);
        Assert.IsFalse(plain.IsCode);
    }
}
