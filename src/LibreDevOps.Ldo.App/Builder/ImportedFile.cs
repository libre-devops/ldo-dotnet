using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// Reads a file a person chose to import: its text, or why it could not be read. A runbook is a
/// few kilobytes, so anything over a megabyte is refused unread rather than taken into memory.
/// </summary>
public static class ImportedFile
{
    /// <summary>The largest file read.</summary>
    public const long MaxBytes = 1024 * 1024;

    /// <summary>Reads the file.</summary>
    /// <param name="path">The file chosen.</param>
    /// <returns>Its text, or null and why.</returns>
    public static (string? Text, string? Problem) Read(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        TextValue file = new("file", Path.GetFileName(path));
        try
        {
            FileInfo found = new(path);
            if (found.Length > MaxBytes)
            {
                return (null, AppTexts.BuilderImportTooLarge.Format(file));
            }

            return (File.ReadAllText(path), null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return (null, AppTexts.BuilderImportUnreadable.Format(file, new TextValue("problem", error.Message)));
        }
    }
}
