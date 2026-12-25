using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Adds a profile to a settings file's text, after the last one under microsoft.profiles, and
/// leaves every other character as it was: the person's comments, layout and other sections stay
/// theirs. The result is read back with the same reader the app opens with before it is given.
/// </summary>
public static class ProfileAdding
{
    private static readonly JsonReaderOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The settings file's text with the profile added.</summary>
    /// <param name="text">The file's text as it is.</param>
    /// <param name="profile">The profile to add.</param>
    /// <param name="path">Where the file is, for what a problem says.</param>
    /// <returns>The text with the profile added.</returns>
    /// <exception cref="ConfigException">The file can't be read, has no microsoft.profiles to add to, has a profile of that name already, or would not be read with it added.</exception>
    public static string Into(string text, NewProfile profile, string path)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(profile);
        string name = profile.Name.Trim();
        AppSettings before = AppSettings.From(Core.Settings.SettingsFile.Parse(text, path));
        if (before.Microsoft.Profiles.Any(each => each.Name == name))
        {
            throw new ConfigException(AppTexts.AddProfileTaken.With(new TextValue("name", name)), AppTexts.AddProfileTakenHint.With());
        }

        byte[] bytes = Encoding.UTF8.GetBytes(text);
        Place place = Find(bytes) ?? throw new ConfigException(AppTexts.AddProfileNowhere.With(new TextValue("path", path)), AppTexts.AddProfileNowhereHint.With());
        string added = Encoding.UTF8.GetString(bytes, 0, place.At) + Written(text, bytes, place, profile with { Name = name }) + Encoding.UTF8.GetString(bytes, place.At, bytes.Length - place.At);
        AppSettings after = AppSettings.From(Core.Settings.SettingsFile.Parse(added, path));
        return after.Microsoft.Profiles.Count == before.Microsoft.Profiles.Count + 1 && after.Microsoft.Profiles.Any(each => each.Name == name)
            ? added
            : throw new ConfigException(AppTexts.AddProfileNowhere.With(new TextValue("path", path)), AppTexts.AddProfileNowhereHint.With());
    }

    // Where the profile goes: just after the last profile's value, or just inside the braces of an
    // empty profiles; and where the line holding those braces starts, to indent from.
    private readonly record struct Place(int At, bool Empty, int Opening, int FirstMember);

    private static Place? Find(byte[] bytes)
    {
        Utf8JsonReader reader = new(bytes, Options);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return null;
        }

        return Member(ref reader, "microsoft") && reader.TokenType == JsonTokenType.StartObject && Member(ref reader, "profiles") && reader.TokenType == JsonTokenType.StartObject
            ? Profiles(ref reader)
            : null;
    }

    // Moves the reader, inside an object, onto the value of the key named; false when the object
    // ends without it.
    private static bool Member(ref Utf8JsonReader reader, string key)
    {
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            bool found = reader.ValueTextEquals(key);
            _ = reader.Read();
            if (found)
            {
                return true;
            }

            reader.Skip();
        }

        return false;
    }

    private static Place Profiles(ref Utf8JsonReader reader)
    {
        int opening = (int)reader.TokenStartIndex;
        int first = -1;
        int end = opening + 1;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            first = first < 0 ? (int)reader.TokenStartIndex : first;
            _ = reader.Read();
            reader.Skip();
            end = (int)reader.BytesConsumed;
        }

        return new Place(end, first < 0, opening, first);
    }

    // The profile's own text, indented as the file is: one step in from the line with the
    // profiles' brace, or as the first profile is.
    private static string Written(string text, byte[] bytes, Place place, NewProfile profile)
    {
        string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        string outer = Indent(bytes, place.Opening);
        string inner = place.Empty ? string.Empty : Indent(bytes, place.FirstMember);
        string step = inner.Length > outer.Length && inner.StartsWith(outer, StringComparison.Ordinal) ? inner[outer.Length..] : "  ";
        string member = outer + step;
        string written = (place.Empty ? string.Empty : ",") + newline + member + Member(profile, member, step, newline);
        return place.Empty ? written + newline + outer : written;
    }

    /// <summary>The profile as it goes into the file, for a form to show: its name, then its keys.</summary>
    /// <param name="profile">The profile.</param>
    /// <returns>The text, indented two spaces a step.</returns>
    public static string Text(NewProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return Member(profile with { Name = profile.Name.Trim() }, string.Empty, "  ", Environment.NewLine);
    }

    // "name": { and its keys, one a line a step in, then the closing brace at the indent given.
    private static string Member(NewProfile profile, string indent, string step, string newline)
    {
        StringBuilder written = new();
        _ = written.Append(Quoted(profile.Name)).Append(": {");
        IReadOnlyList<KeyValuePair<string, string>> fields = profile.Fields;
        for (int i = 0; i < fields.Count; i++)
        {
            _ = written.Append(newline).Append(indent).Append(step).Append(Quoted(fields[i].Key)).Append(": ").Append(Quoted(fields[i].Value)).Append(i < fields.Count - 1 ? "," : string.Empty);
        }

        return written.Append(newline).Append(indent).Append('}').ToString();
    }

    // The spaces and tabs a line starts with: the line that holds the byte at the position.
    private static string Indent(byte[] bytes, int at)
    {
        int start = at;
        while (start > 0 && bytes[start - 1] != (byte)'\n')
        {
            start--;
        }

        int stop = start;
        while (stop < bytes.Length && bytes[stop] is (byte)' ' or (byte)'\t')
        {
            stop++;
        }

        return Encoding.UTF8.GetString(bytes, start, stop - start);
    }

    private static string Quoted(string value) => "\"" + JsonEncodedText.Encode(value).ToString() + "\"";
}
