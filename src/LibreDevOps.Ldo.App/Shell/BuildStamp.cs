using System.Reflection;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// Which build this is: a release shows its version, and any other build the commit it was made
/// from, so it is plain which code is running.
/// </summary>
/// <param name="Version">The version, such as 0.1.0.</param>
/// <param name="Commit">The commit the build was made from, or null when the build did not say.</param>
/// <param name="IsRelease">Whether it was built from its own release tag.</param>
public sealed record BuildStamp(string Version, string? Commit, bool IsRelease)
{
    /// <summary>What the status bar shows: the version for a release, else "dev" and the short commit.</summary>
    public string Shown => IsRelease || Commit is null ? Version : $"dev {Commit[..Math.Min(7, Commit.Length)]}";

    /// <summary>All of it, for a tooltip: the version and the whole commit.</summary>
    public string Full => Commit is null ? Version : $"{Version}+{Commit}";

    /// <summary>Reads an assembly's stamp: its informational version, which the SDK ends with +commit, and whether it was marked a release.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The stamp.</returns>
    public static BuildStamp Read(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        bool release = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(meta => meta.Key == "LdoRelease" && meta.Value == "true");
        return From(informational, assembly.GetName().Version?.ToString(3) ?? "0.0.0", release);
    }

    /// <summary>Makes a stamp from an informational version such as 0.1.0+607445c.</summary>
    /// <param name="informational">The informational version, or null.</param>
    /// <param name="fallback">The version when there is none.</param>
    /// <param name="release">Whether it was marked a release.</param>
    /// <returns>The stamp.</returns>
    public static BuildStamp From(string? informational, string fallback, bool release)
    {
        if (string.IsNullOrWhiteSpace(informational))
        {
            return new BuildStamp(fallback, null, release);
        }

        int plus = informational.IndexOf('+', StringComparison.Ordinal);
        if (plus < 0)
        {
            return new BuildStamp(informational, null, release);
        }

        string commit = informational[(plus + 1)..];
        return new BuildStamp(informational[..plus], commit.Length > 0 && commit.All(char.IsAsciiHexDigit) ? commit : null, release);
    }
}
