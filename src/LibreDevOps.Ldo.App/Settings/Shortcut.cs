namespace LibreDevOps.Ldo.App.Settings;

/// <summary>A key the app answers to, and what it does.</summary>
/// <param name="Keys">The keys, as they are pressed.</param>
/// <param name="What">What they do.</param>
public sealed record Shortcut(string Keys, string What);
