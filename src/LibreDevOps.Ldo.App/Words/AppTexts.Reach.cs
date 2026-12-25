using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: what a profile's sign-in is known not to reach, said before a run.</summary>
public static partial class AppTexts
{
    /// <summary>A hunt in Defender XDR, on a profile that signs in with the Azure CLI: Graph's hunting permission is never in its token.</summary>
    public static readonly TextEntry ReachCantHunt = new("reach.cant.hunt", "Can't run with Azure CLI sign-in. Select a workspace, or open a profile with browser sign-in (Settings, Add a profile, adds one).");

    /// <summary>A step whose Graph permission is never in the Azure CLI's token: incidents, and PIM for Entra roles and groups.</summary>
    public static readonly TextEntry ReachCant = new("reach.cant", "Can't run with Azure CLI sign-in. Open a profile with browser sign-in (Settings, Add a profile, adds one).");

    /// <summary>The approvals check on a profile that signs in with the Azure CLI: it reads the Azure area and says the others couldn't be read.</summary>
    public static readonly TextEntry ReachApprovals = new("reach.approvals", "With Azure CLI sign-in, only Azure role requests are read. For Entra roles and groups, open a profile with browser sign-in (Settings, Add a profile, adds one).");

    /// <summary>The detection rules check on a profile that signs in with the Azure CLI: its token carries the permission only once an admin has consented it.</summary>
    public static readonly TextEntry ReachDetections = new("reach.detections", "With Azure CLI sign-in, runs only if an admin has consented to CustomDetection.Read.All for the Azure CLI app. Otherwise, open a profile with browser sign-in (Settings, Add a profile, adds one).");

    /// <summary>The cases check on a profile that signs in with the Azure CLI: its token carries the permission only once an admin has consented it.</summary>
    public static readonly TextEntry ReachCases = new("reach.cases", "With Azure CLI sign-in, runs only if an admin has consented to CaseManagement.Read.All for the Azure CLI app. Otherwise, open a profile with browser sign-in (Settings, Add a profile, adds one).");

    /// <summary>The hunt in the list of steps to add, when the runbook runs on a profile that signs in with the Azure CLI.</summary>
    public static readonly TextEntry ReachBlockHunt = new("reach.block.hunt", "With Azure CLI sign-in, runs only in a workspace.");

    /// <summary>A step a profile signing in with the Azure CLI can't run: in the list of steps to add, and in a runbook page's step panel.</summary>
    public static readonly TextEntry ReachBlockCant = new("reach.block.cant", "Can't run with Azure CLI sign-in.");

    /// <summary>The PIM step in the list of steps to add, on a profile that signs in with the Azure CLI.</summary>
    public static readonly TextEntry ReachBlockPim = new("reach.block.pim", "With Azure CLI sign-in, Azure roles only.");

    /// <summary>The approvals check in the list of steps to add, on a profile that signs in with the Azure CLI.</summary>
    public static readonly TextEntry ReachBlockApprovals = new("reach.block.approvals", "With Azure CLI sign-in, reads Azure role requests only.");

    /// <summary>The checks of a device check that the Azure CLI's sign-in can't make, said on its card and the run page.</summary>
    public static readonly TextEntry ReachDeviceChecks = new("reach.device.checks", "With Azure CLI sign-in, {checks} can't be checked. To check them, open a profile with browser sign-in.");

    /// <summary>The same, said in the list of steps to add.</summary>
    public static readonly TextEntry ReachBlockDeviceChecks = new("reach.block.device.checks", "With Azure CLI sign-in, Entra and Defender checks only.");

    /// <summary>The cases and detection rules checks in the list of steps to add, on a profile that signs in with the Azure CLI.</summary>
    public static readonly TextEntry ReachBlockConsent = new("reach.block.consent", "With Azure CLI sign-in, runs only with admin consent.");

    /// <summary>The run page's line before a run, naming the steps the open profile's sign-in can't run. Nothing is stopped.</summary>
    public static readonly TextEntry ReachRun = new(
        "reach.run",
        "Can't run with Azure CLI sign-in: {steps}. Open a profile with browser sign-in, or select the step, then Disable on this device.",
        "Can't run with Azure CLI sign-in: {steps}. Open a profile with browser sign-in, or select each step, then Disable on this device.");

    /// <summary>
    /// Put before a refused step's own hint when a PIM step activated a role earlier in the run:
    /// an activation can take a while to reach every service, and no time is promised.
    /// </summary>
    public static readonly TextEntry ReachFresh = new(
        "reach.fresh",
        "{roles} was activated in this run and may not have taken effect yet. Try again later with Re-run failed steps.",
        "{roles} were activated in this run and may not have taken effect yet. Try again later with Re-run failed steps.");
}
