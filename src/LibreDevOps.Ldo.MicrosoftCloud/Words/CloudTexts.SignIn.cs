using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: clouds and signing in.</summary>
public static partial class CloudTexts
{
    /// <summary>A cloud name the app does not know.</summary>
    public static readonly TextEntry CloudUnknown = new("cloud.unknown", "'{name}' is not a cloud the app knows.");

    /// <summary>What to do about an unknown cloud.</summary>
    public static readonly TextEntry CloudUnknownHint = new("cloud.unknown.hint", "Use one of public, usgov or china.");
}
