using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// What a step that changes something would send, shown by a preview in place of sending it: a
/// comment as it would be added, an issue's description, a request. It is made from what the step
/// would send, never written out beside it.
/// </summary>
/// <param name="Label">What it is, such as comment or HTTP request.</param>
/// <param name="Text">The text, as it would be sent, or as the service shows what is sent.</param>
public sealed record StepDraft(Phrase Label, string Text);
