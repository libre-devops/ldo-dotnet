namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>Where in the code a span was started: searching the repository for its function finds the code.</summary>
/// <param name="Function">The type's full name and the method's, such as LibreDevOps.Ldo.Core.Http.ApiClient.AttemptAsync.</param>
/// <param name="File">The source file, from the repository's root, with forward slashes.</param>
/// <param name="Line">The line the span was started on.</param>
public readonly record struct CodeSite(string Function, string File, int Line);
