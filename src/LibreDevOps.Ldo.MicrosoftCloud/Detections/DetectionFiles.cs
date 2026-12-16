using System.Text;

namespace LibreDevOps.Ldo.MicrosoftCloud.Detections;

/// <summary>What became of one exported rule on disk.</summary>
public enum WriteResult
{
    /// <summary>It was written.</summary>
    Written,

    /// <summary>A file was there already, and nothing said to overwrite it.</summary>
    Kept,

    /// <summary>A link was in the way, so it was not written.</summary>
    Refused,
}

/// <summary>One exported rule, where it was to go, and what became of it.</summary>
/// <param name="Exported">The rule as a file.</param>
/// <param name="Target">Where it was to go.</param>
/// <param name="Result">What became of it.</param>
public sealed record WrittenRule(ExportedRule Exported, string Target, WriteResult Result);

/// <summary>
/// Writes exported rules under a folder, as <c>ldo xdr detections export</c> does: each at its
/// path, making folders as needed. A file already there is kept unless told to overwrite it. A
/// link in the way is never written through, and nothing is written outside the folder (each path
/// is made of letters, digits and hyphens anyway, so this is a second guard, not the first).
/// </summary>
public static class DetectionFiles
{
    private static readonly UTF8Encoding NoMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Writes each rule under a folder.</summary>
    /// <param name="exported">The rules as files.</param>
    /// <param name="folder">The folder.</param>
    /// <param name="force">Whether to overwrite files already there.</param>
    /// <returns>What became of each.</returns>
    public static IReadOnlyList<WrittenRule> WriteAll(IEnumerable<ExportedRule> exported, string folder, bool force)
    {
        ArgumentNullException.ThrowIfNull(exported);
        ArgumentNullException.ThrowIfNull(folder);
        string root = Resolved(folder);
        List<WrittenRule> results = [];
        foreach (ExportedRule item in exported)
        {
            string target = Path.Join(folder, item.Path.Replace('/', Path.DirectorySeparatorChar));
            results.Add(new WrittenRule(item, target, WriteOne(item, target, root, force)));
        }

        return results;
    }

    private static WriteResult WriteOne(ExportedRule item, string target, string root, bool force)
    {
        string parent = Path.GetDirectoryName(target)!;
        if (File.Exists(target) && new FileInfo(target).LinkTarget is not null)
        {
            return WriteResult.Refused;
        }

        if (Directory.Exists(parent) && !Inside(Resolved(parent), root))
        {
            return WriteResult.Refused;
        }

        if (File.Exists(target) && !force)
        {
            return WriteResult.Kept;
        }

        Directory.CreateDirectory(parent);
        if (!Inside(Resolved(parent), root))
        {
            return WriteResult.Refused;
        }

        File.WriteAllText(target, item.Text, NoMark);
        return WriteResult.Written;
    }

    // A folder's full path, with a link followed to where it ends.
    private static string Resolved(string folder)
    {
        DirectoryInfo directory = new(Path.GetFullPath(folder));
        string full = directory.Exists && directory.LinkTarget is not null ? directory.ResolveLinkTarget(returnFinalTarget: true)!.FullName : directory.FullName;
        return Path.TrimEndingDirectorySeparator(full);
    }

    private static bool Inside(string path, string root) =>
        path.Equals(root, StringComparison.Ordinal) || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
}
