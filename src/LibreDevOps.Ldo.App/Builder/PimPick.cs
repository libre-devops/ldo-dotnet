using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>An eligible role as a PIM step picks it.</summary>
/// <param name="Standing">The role, as PIM has it.</param>
/// <param name="Scope">The scope the step names it by, when its name alone could be another's; else null.</param>
public sealed record PimPick(Standing Standing, string? Scope);
