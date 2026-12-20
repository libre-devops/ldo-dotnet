using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>What a pick field says of its list.</summary>
/// <param name="Missing">Beside a value kept in the runbook that the list doesn't hold.</param>
/// <param name="Empty">Under the list when it holds nothing.</param>
/// <param name="NoList">Under the field when there is no list to read.</param>
/// <param name="Prompt">In the box while nothing is picked, such as "Select a role".</param>
public sealed record PickWords(TextEntry Missing, TextEntry Empty, TextEntry NoList, TextEntry Prompt);
