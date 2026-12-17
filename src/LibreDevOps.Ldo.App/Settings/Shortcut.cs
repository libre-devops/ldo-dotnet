using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
namespace LibreDevOps.Ldo.App.Settings;

/// <summary>A key the app answers to, and what it does.</summary>
/// <param name="Keys">The keys, as they are pressed.</param>
/// <param name="What">What they do.</param>
public sealed record Shortcut(string Keys, string What)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenShortcut.Format(new TextValue("keys", Keys), new TextValue("what", What));
}
