namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>Turns the path the compiler gives a source file into one from the repository's root.</summary>
public static class SourcePath
{
    /// <summary>Cuts a source file's path at the repository's src or tests folder, so that no folder of the machine that built it is ever on a span.</summary>
    /// <param name="path">The path, as the compiler gave it: from any machine, with either kind of slash.</param>
    /// <returns>The path from the repository's root, such as src/LibreDevOps.Ldo.Core/Http/ApiClient.cs; only the file's name when it is in neither folder.</returns>
    public static string FromRepositoryRoot(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string forward = path.Replace('\\', '/');

        // The last one is the repository's: a folder above it could be called src too.
        int at = Math.Max(forward.LastIndexOf("/src/", StringComparison.Ordinal), forward.LastIndexOf("/tests/", StringComparison.Ordinal));
        return at >= 0 ? forward[(at + 1)..] : forward[(forward.LastIndexOf('/') + 1)..];
    }
}
