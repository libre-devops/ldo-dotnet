namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the APIs the settings file names, and the HTTP request step that reads them.</summary>
public static partial class CoreTexts
{
    /// <summary>An API's id the settings file can't use.</summary>
    public static readonly TextEntry ApisBadId = new("apis.bad.id", "Invalid API id: {id}.");

    /// <summary>What an API's id may be.</summary>
    public static readonly TextEntry ApisBadIdHint = new("apis.bad.id.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A step's API that has no password kept for it.</summary>
    public static readonly TextEntry ApisNoPassword = new("apis.no.password", "{api}: no password set.");

    /// <summary>A step's API that has no token kept for it.</summary>
    public static readonly TextEntry ApisNoToken = new("apis.no.token", "{api}: no token set.");

    /// <summary>Where a password or token is set.</summary>
    public static readonly TextEntry ApisNoSecretHint = new("apis.no.secret.hint", "Set it in Settings > APIs. It's stored in Windows Credential Manager, not the settings file.");

    /// <summary>Hint: an API refused the user and password.</summary>
    public static readonly TextEntry ApisHintPassword = new("apis.hint.password", "The API rejected the user and password. Check the user in the settings file and the password in Settings > APIs.");

    /// <summary>Hint: an API refused the token.</summary>
    public static readonly TextEntry ApisHintToken = new("apis.hint.token", "The API rejected the token. Check that it hasn't expired, then set a new one in Settings > APIs.");

    /// <summary>Hint: an API with no sign-in asked for one.</summary>
    public static readonly TextEntry ApisHintNoAuth = new("apis.hint.no.auth", "The API requires a sign-in. Set its auth to basic or bearer in the settings file.");

    /// <summary>Hint: signed in, but not allowed.</summary>
    public static readonly TextEntry ApisHintForbidden = new("apis.hint.forbidden", "The account doesn't have access to this path. Ask the API's owner for access, or check the password or token in Settings > APIs.");

    /// <summary>Hint: there is nothing at the path.</summary>
    public static readonly TextEntry ApisHintNotFound = new("apis.hint.not.found", "Check the step's path and the API's base URL in the settings file.");

    /// <summary>An answer that pointed somewhere else, which is never followed.</summary>
    public static readonly TextEntry ApisRedirected = new("apis.redirected", "{api}: GET {path} was redirected to {location}. Redirects aren't followed.");

    /// <summary>An answer that said to look elsewhere without saying where.</summary>
    public static readonly TextEntry ApisRedirectedNowhere = new("apis.redirected.nowhere", "{api}: GET {path} returned a redirect (HTTP {status}). Redirects aren't followed.");

    /// <summary>What to do about a redirect.</summary>
    public static readonly TextEntry ApisRedirectedHint = new("apis.redirected.hint", "If the API has moved, change its base URL in the settings file.");

    /// <summary>A path as written that can't go under an API's base URL.</summary>
    public static readonly TextEntry ApisPathBad = new("apis.path.bad", "{api}: the path {path} can't be used.");

    /// <summary>What a path may be.</summary>
    public static readonly TextEntry ApisPathBadHint = new("apis.path.bad.hint", "A path goes under the API's base URL, such as v1/changes, with no '.' or '..' segment, empty segment, backslash, '?', '#', scheme or control characters.");

    /// <summary>A value given at Run that can't go in a path.</summary>
    public static readonly TextEntry ApisPathValue = new("apis.path.value", "{name} can't go in the path: {value}.");

    /// <summary>What a value in a path may be.</summary>
    public static readonly TextEntry ApisPathValueHint = new("apis.path.value.hint", "A value in a path can't be '.' or '..', or have '/', backslash, '%', '?', '#' or control characters. Run again with another value.");

    /// <summary>A value the path needs that was left empty.</summary>
    public static readonly TextEntry ApisPathValueEmpty = new("apis.path.value.empty", "The path needs a value for {name}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry ApisPathValueEmptyHint = new("apis.path.value.empty.hint", "Run again with a value for it.");

    /// <summary>A value given at Run that can't go in the query.</summary>
    public static readonly TextEntry ApisQueryValue = new("apis.query.value", "{name} can't go in the query: it has control characters.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry ApisQueryValueHint = new("apis.query.value.hint", "Run again with a value of one line.");

    /// <summary>A query parameter's name that can't be used.</summary>
    public static readonly TextEntry ApisQueryName = new("apis.query.name", "{api}: the query parameter {name} can't be used.");

    /// <summary>What a query parameter's name may be.</summary>
    public static readonly TextEntry ApisQueryNameHint = new("apis.query.name.hint", "A parameter's name has letters, digits, '_', '.', '-', '[' and ']', and may start with '$'. A name for a secret, such as api_key or token, can't be used: secrets aren't kept in runbooks.");

    /// <summary>A request that would have left the API's base URL, which is never sent.</summary>
    public static readonly TextEntry ApisLeftBase = new("apis.left.base", "{api}: blocked a request to {path}: it isn't under the API's base URL.");

    /// <summary>A response without the list a step's rows name.</summary>
    public static readonly TextEntry ApisNoList = new("apis.no.list", "{api}: the response has no list at {rows}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry ApisNoListHint = new("apis.no.list.hint", "Check the step's rows: it names the list in the response, such as items or data.items. Leave it empty when the response is the list.");

    /// <summary>A list with no rows.</summary>
    public static readonly TextEntry ApisRowsNone = new("apis.rows.none", "{api} returned no rows.");

    /// <summary>A list of one row.</summary>
    public static readonly TextEntry ApisRowsOne = new("apis.rows.one", "{api} returned 1 row.");

    /// <summary>A list of rows.</summary>
    public static readonly TextEntry ApisRowsMany = new("apis.rows.many", "{api} returned {count} rows.");

    /// <summary>No rows, where at least one was expected.</summary>
    public static readonly TextEntry ApisRowsMissing = new("apis.rows.missing", "{api} returned no rows, expected at least one.");

    /// <summary>A row, where none was expected.</summary>
    public static readonly TextEntry ApisRowUnexpected = new("apis.row.unexpected", "{api} returned 1 row, expected none.");

    /// <summary>Rows, where none were expected.</summary>
    public static readonly TextEntry ApisRowsUnexpected = new("apis.rows.unexpected", "{api} returned {count} rows, expected none.");

    /// <summary>One object, shown as its fields.</summary>
    public static readonly TextEntry ApisObject = new("apis.object", "{api} returned an object.");

    /// <summary>One value that is neither a list nor an object.</summary>
    public static readonly TextEntry ApisScalar = new("apis.scalar", "{api} returned a single value.");

    /// <summary>Text that isn't JSON, shown as it came.</summary>
    public static readonly TextEntry ApisNotJson = new("apis.not.json", "{api} returned text, not JSON.");

    /// <summary>An answer with nothing in it.</summary>
    public static readonly TextEntry ApisEmpty = new("apis.empty", "{api} returned no content.");

    /// <summary>An answer that isn't text, which is never shown.</summary>
    public static readonly TextEntry ApisBinary = new("apis.binary", "{api} returned {bytes} bytes that aren't text.");

    /// <summary>Label: the API a step reads.</summary>
    public static readonly TextEntry ApisApiLabel = new("apis.api.label", "API", kind: TextKind.Label);

    /// <summary>Label: the request a step sends.</summary>
    public static readonly TextEntry ApisRequestLabel = new("apis.request.label", "request", kind: TextKind.Label);

    /// <summary>Label: the answer's status.</summary>
    public static readonly TextEntry ApisStatusLabel = new("apis.status.label", "status", kind: TextKind.Label);

    /// <summary>Label: where the rows are in the answer.</summary>
    public static readonly TextEntry ApisRowsLabel = new("apis.rows.label", "rows", kind: TextKind.Label);

    /// <summary>Label: the columns a step shows.</summary>
    public static readonly TextEntry ApisColumnsLabel = new("apis.columns.label", "columns", kind: TextKind.Label);

    /// <summary>Label: what a step expects.</summary>
    public static readonly TextEntry ApisExpectLabel = new("apis.expect.label", "expected", kind: TextKind.Label);

    /// <summary>Label: how much of the answer is shown.</summary>
    public static readonly TextEntry ApisShowingLabel = new("apis.showing.label", "showing", kind: TextKind.Label);

    /// <summary>Label: the answer as text.</summary>
    public static readonly TextEntry ApisResponseLabel = new("apis.response.label", "response", kind: TextKind.Label);

    /// <summary>Label: the columns named that no row has.</summary>
    public static readonly TextEntry ApisMissingLabel = new("apis.missing.label", "not found", kind: TextKind.Label);

    /// <summary>Label: how an API is signed in to.</summary>
    public static readonly TextEntry ApisAuthLabel = new("apis.auth.label", "auth", kind: TextKind.Label);

    /// <summary>The first rows of more.</summary>
    public static readonly TextEntry ApisFirstRows = new("apis.first.rows", "first {most} of {count} rows");

    /// <summary>The first fields of more.</summary>
    public static readonly TextEntry ApisFirstFields = new("apis.first.fields", "first {most} of {count} fields");

    /// <summary>The first characters of more.</summary>
    public static readonly TextEntry ApisFirstCharacters = new("apis.first.characters", "first {most} of {count} characters");

    /// <summary>What a step expects: at least one row.</summary>
    public static readonly TextEntry ApisExpectSome = new("apis.expect.some", "at least one row (warning if none found)");

    /// <summary>What a step expects: no rows.</summary>
    public static readonly TextEntry ApisExpectNone = new("apis.expect.none", "no rows (warning if any found)");

    /// <summary>An API signed in to with nothing.</summary>
    public static readonly TextEntry ApisAuthNone = new("apis.auth.none", "none");

    /// <summary>An API signed in to with a user and password.</summary>
    public static readonly TextEntry ApisAuthBasic = new("apis.auth.basic", "basic, as {user}");

    /// <summary>An API signed in to with a token.</summary>
    public static readonly TextEntry ApisAuthBearer = new("apis.auth.bearer", "bearer token");

    /// <summary>An API that needs no sign-in, so there is nothing to set.</summary>
    public static readonly TextEntry ApisCheckNoAuth = new("apis.check.no.auth", "{api} doesn't need a sign-in.");

    /// <summary>An API with its password set.</summary>
    public static readonly TextEntry ApisCheckPassword = new("apis.check.password", "{api}: password set.");

    /// <summary>An API with its token set.</summary>
    public static readonly TextEntry ApisCheckToken = new("apis.check.token", "{api}: token set.");
}
