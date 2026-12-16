using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Fields;

/// <summary>Checks ids. An id that goes into an address or a filter comes through here first, so nothing else ever does.</summary>
public static partial class Guids
{
    /// <summary>Whether text is a GUID in the 8-4-4-4-12 form, white space around it aside.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True when it is one.</returns>
    public static bool IsGuid(string text) => Shape().IsMatch(text.Trim());

    /// <summary>Gives text as a lower-case GUID, or refuses it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="what">What it should be, with its article, such as an object id.</param>
    /// <returns>The GUID, trimmed and in lower case.</returns>
    /// <exception cref="InputException">It is not a GUID.</exception>
    public static string Require(string text, string what) => IsGuid(text)
#pragma warning disable CA1308 // Services write ids in lower case, and an id is compared as it is written: this is not a check of text against text.
        ? text.Trim().ToLowerInvariant()
#pragma warning restore CA1308
        : throw new InputException(CoreTexts.FieldsNotGuid.With(new TextValue("value", text), new TextValue("what", what)));

    // \z and not $: $ lets a line break through at the end.
    [GeneratedRegex(@"\A[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Shape();
}
