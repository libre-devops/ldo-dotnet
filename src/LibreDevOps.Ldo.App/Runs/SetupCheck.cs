using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The runbook every profile has, beside the team's own: it reads, changing nothing, whether each
/// part of the day's work can be reached, so a first run, or a morning when something stopped
/// working, says which part and why.
/// </summary>
public static class SetupCheck
{
    /// <summary>The smallest question to ask hunting: <c>AlertInfo</c> is in every Defender XDR tenant, whatever it holds.</summary>
    public const string Query = """
        AlertInfo
        | take 1
        | project Timestamp
        """;

    /// <summary>Makes the runbook for a profile.</summary>
    /// <param name="session">The Microsoft profile's session.</param>
    /// <param name="jira">The Atlassian profile's session, or null when there is none: then Jira is not checked.</param>
    /// <param name="apis">The APIs the settings file names: each that takes a password or token has it checked; none when null.</param>
    /// <returns>The runbook.</returns>
    public static Runbook For(ProfileSession session, AtlassianSession? jira, HttpApis? apis = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        List<RunbookStep> steps =
        [
            // The way out is tried first and on its own: when it fails, the steps after say why too.
            new NetworkStep("network", AppTexts.SetupNetworkName.With(), AppTexts.SetupNetworkPurpose.With(), [], session),
            // Its PIM read asks Resource Manager and Graph, and its hunt Graph.
            new SignInStep("sign-in", AppTexts.StepSignInName.With(), AppTexts.SetupSignInPurpose.With(), session, services: () => [CloudService.ResourceManager, CloudService.Graph]),
            new PimReadStep("pim", AppTexts.StepPimReadName.With(), AppTexts.StepPimReadPurpose.With(), ["sign-in"], session),
            new HuntStep("hunting", AppTexts.SetupHuntName.With(), AppTexts.SetupHuntPurpose.With(), Query, session.Hunts, ["sign-in"]),
        ];

        // Jira has its own sign-in, so it is checked beside Azure rather than after it.
        if (jira is not null)
        {
            steps.Add(new JiraCheckStep("jira", AppTexts.StepJiraCheckName.With(), AppTexts.StepJiraCheckPurpose.With(), [], jira));
        }

        // Each API's password or token is looked for in the store, beside the rest: nothing is sent
        // to an API, whose paths the app doesn't know. One with no sign-in has nothing to check.
        foreach (HttpApi api in (apis?.All ?? []).Where(api => api.TakesSecret))
        {
            steps.Add(new ApiCheckStep($"api-{api.Id}", AppTexts.SetupApiName.With(new TextValue("api", api.Name)), AppTexts.SetupApiPurpose.With(), apis!, api));
        }

        return new Runbook(RunbookSettings.SetupCheckId, AppTexts.SetupName.With(), AppTexts.SetupPurpose.With(), steps) { Starting = session.SignIn.ForgetNeedsPerson };
    }
}
