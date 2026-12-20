using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class NoApiStepTests
{
    // It stands in for a request to an API this computer's settings file doesn't name: it reads and
    // changes nothing, names the API in its plan, and fails saying where to add it.
    [TestMethod]
    public async Task It_names_its_api_and_fails_saying_where_to_add_it()
    {
        NoApiStep step = new("changes", AppTexts.StepHttpName.With(), AppTexts.StepHttpPurpose.With(), ["sign-in"], "itsm");

        ConfigException missing = await Assert.ThrowsExactlyAsync<ConfigException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("itsm", StepKind.Query, false, "sign-in"), (step.Api, step.Kind, step.Changes, step.DependsOn.Single()));
        Assert.AreEqual(("step.no.api", "step.no.api.hint"), (missing.Code, missing.Hint?.Code));
        Assert.AreEqual(("API", "itsm (not in the settings file)"), (step.Plan.Single().Label.ToString(), step.Plan.Single().Value));
    }
}
