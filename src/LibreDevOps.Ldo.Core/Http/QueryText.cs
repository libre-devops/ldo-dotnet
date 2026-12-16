using System.Text;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Encodes a query: every name and value escaped, a space as %20, nothing left out.</summary>
internal static class QueryText
{
    /// <summary>Encodes the pairs, joined by ampersands.</summary>
    /// <param name="pairs">The names and values, not yet encoded.</param>
    /// <returns>The query, with no question mark.</returns>
    public static string Encode(IReadOnlyList<KeyValuePair<string, string>> pairs)
    {
        StringBuilder text = new();
        foreach (KeyValuePair<string, string> pair in pairs)
        {
            if (text.Length > 0)
            {
                text.Append('&');
            }

            text.Append(Uri.EscapeDataString(pair.Key)).Append('=').Append(Uri.EscapeDataString(pair.Value));
        }

        return text.ToString();
    }
}
