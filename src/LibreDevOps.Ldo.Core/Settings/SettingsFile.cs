using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Settings;

/// <summary>
/// Reads the settings file: JSON, with the comments and trailing commas a person writes. A file
/// that is not there reads as empty. It never holds a secret.
/// </summary>
public static class SettingsFile
{
    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>Reads the file's top level.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its top level, empty when there is no file.</returns>
    /// <exception cref="ConfigException">The file cannot be read, or is not a JSON object.</exception>
    public static SettingsTable Load(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            text = "{}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw Unreadable(path, error.Message);
        }

        return Parse(text, path);
    }

    /// <summary>Reads settings from their text.</summary>
    /// <param name="json">The text.</param>
    /// <param name="path">Where it came from, to name in a problem.</param>
    /// <returns>Its top level.</returns>
    /// <exception cref="ConfigException">The text is not a JSON object.</exception>
    public static SettingsTable Parse(string json, string path)
    {
        try
        {
            // A clone outlives the document, so nothing here needs disposing by the reader.
            using JsonDocument document = JsonDocument.Parse(json, Options);
            return SettingsTable.Root(path, document.RootElement.Clone());
        }
        catch (JsonException error)
        {
            throw Unreadable(path, error.Message);
        }
    }

    private static ConfigException Unreadable(string path, string problem) => new(
        CoreTexts.SettingsUnreadable.With(new TextValue("path", path), new TextValue("problem", problem)),
        CoreTexts.SettingsUnreadableHint.With());
}
