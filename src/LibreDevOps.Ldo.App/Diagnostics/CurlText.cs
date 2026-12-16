using System.Text;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>
/// A request as a curl command for a POSIX shell, to send it again by hand. The token is never in it: the command
/// reads it from the shell's TOKEN, and a Basic sign-in's account from EMAIL, as the person sets them.
/// </summary>
public static class CurlText
{
    /// <summary>The command for one request.</summary>
    /// <param name="exchange">The request.</param>
    /// <returns>One line, or two when the body was cut: a comment saying so comes first.</returns>
    public static string Of(HttpExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        StringBuilder line = new("curl");
        if (exchange.Method != "GET")
        {
            _ = line.Append(" -X ").Append(exchange.Method);
        }

        _ = line.Append(' ').Append(Quoted(exchange.Url.AbsoluteUri));
        if (exchange.AuthScheme == "Basic")
        {
            _ = line.Append(" -u \"$EMAIL:$TOKEN\"");
        }
        else if (exchange.AuthScheme is { } scheme)
        {
            // The scheme is the app's own word, Bearer, and the shell fills in the token.
            _ = line.Append(" -H \"Authorization: ").Append(scheme).Append(" $TOKEN\"");
        }
        _ = line.Append(" -H 'Accept: application/json'");
        if (exchange.RequestJson is { } json)
        {
            _ = line.Append(" -H 'Content-Type: application/json' --data-raw ").Append(Quoted(json));
        }

        return exchange.RequestJsonCut ? AppTexts.DiagnosticsCurlCut.Format() + "\n" + line : line.ToString();
    }

    // In single quotes a shell takes everything as it is, apart from a single quote, which ends
    // them: one is written as '\'', which ends the quotes, adds the quote, and starts them again.
    internal static string Quoted(string text) => "'" + text.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
}
