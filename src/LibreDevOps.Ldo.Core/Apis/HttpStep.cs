using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// A runbook step that sends one GET to an API the settings file names, changing nothing, and gives
/// what came back (<see cref="ApiRows" />): a list as its table, which a Jira record includes, a
/// condition asks about and a hunt after it may be given a column of. The request is the API's base
/// URL, the step's path and its query, filled with the runbook's inputs and the day of the run, and
/// never with an earlier step's results. It is signed in to as the API's settings say, its password
/// or token read from the store as it is sent; no redirect is followed, and the request line it
/// shows never holds a header.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps it comes after.</param>
/// <param name="apis">The APIs, which send its request.</param>
/// <param name="api">The API it reads.</param>
/// <param name="path">The path under the API's base URL, as written, with placeholders.</param>
/// <param name="query">The query's parameters as written, with placeholders; none when not given.</param>
/// <param name="rows">Where the list is in the answer, such as data.items; null when the answer is the list.</param>
/// <param name="columns">The fields of each row to show; null for the first row's own.</param>
/// <param name="expect">What it expects of the rows; anything when not given.</param>
/// <param name="inputs">What its runbook asks for when it is run, which its placeholders may name; nothing when not given.</param>
/// <param name="runbook">The runbook's name, for <c>{runbook}</c>; empty when not given.</param>
/// <param name="today">
/// The clock whose time zone dates the run, for <c>{date}</c>, as a Jira step's is: the app's,
/// in the zone chosen in Settings. The APIs' own when not given.
/// </param>
public sealed class HttpStep(
    string id,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    HttpApis apis,
    HttpApi api,
    string path,
    IReadOnlyList<KeyValuePair<string, string>>? query = null,
    string? rows = null,
    IReadOnlyList<string>? columns = null,
    ApiExpect expect = ApiExpect.Anything,
    RunInputs? inputs = null,
    string? runbook = null,
    TimeProvider? today = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The API it reads.</summary>
    public HttpApi Api { get; } = api;

    /// <summary>The path under the API's base URL, as written.</summary>
    public string Path { get; } = path;

    /// <summary>The query's parameters as written.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Query { get; } = query ?? [];

    /// <summary>Where the list is in the answer, or null when the answer is the list.</summary>
    public string? Rows { get; } = rows is { Length: > 0 } ? rows : null;

    /// <summary>The fields of each row it shows, or null for the first row's own.</summary>
    public IReadOnlyList<string>? Columns { get; } = columns is { Count: > 0 } ? columns : null;

    /// <summary>What it expects of the rows.</summary>
    public ApiExpect Expect { get; } = expect;

    /// <summary>What its runbook asks for when it is run, and what this run was given.</summary>
    public RunInputs Inputs { get; } = inputs ?? RunInputs.None;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new StepFact(CoreTexts.ApisApiLabel.With(), $"{Api.Name}, {Api.BaseUrl.AbsoluteUri}"),
        new StepFact(CoreTexts.ApisRequestLabel.With(), Written()),
        .. Rows is { } list ? [new StepFact(CoreTexts.ApisRowsLabel.With(), list)] : Array.Empty<StepFact>(),
        .. Columns is { } shown ? [new StepFact(CoreTexts.ApisColumnsLabel.With(), string.Join(", ", shown))] : Array.Empty<StepFact>(),
        .. ApiExpects.Words(Expect) is { } words ? [new StepFact(CoreTexts.ApisExpectLabel.With(), words.ToString())] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    /// <exception cref="ApiException">The API refused the request, redirected it, or gave no answer.</exception>
    /// <exception cref="AuthException">No password or token is set for the API.</exception>
    /// <exception cref="InputException">A value given at Run can't go in the request.</exception>
    /// <exception cref="ConfigException">The path or the query as written can't be sent, or the answer has no list where the rows say.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        // Only the run's own values: an earlier step's results never go into a request.
        string day = (today ?? apis.Clock).GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        IReadOnlyDictionary<string, string> values = RunText.Values(runbook ?? string.Empty, day, Inputs, notes: false);
        string sent = ApiTarget.Path(Api.Name, Path, values);
        ReadRequest request = new("/" + Path.TrimStart('/'), sent, ApiTarget.Query(Api.Name, Query, values)) { AnswerAsIs = true };
        ApiClient client = apis.ClientFor(Api);
        Uri address = client.AddressOf(request);

        // However the path was read, the request goes under the base URL or not at all.
        if (!ApiTarget.IsUnder(address, Api.BaseUrl, sent))
        {
            throw new ApiException(CoreTexts.ApisLeftBase.With(new TextValue("api", Api.Name), new TextValue("path", address.AbsolutePath))) { Api = Api.Name };
        }

        ApiResponse response;
        try
        {
            response = await client.GetAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException refused) when (refused.Status is >= 300 and < 400)
        {
            throw Redirected(refused, address);
        }

        StepOutcome read = ApiRows.Read(Api.Name, response, Rows, Columns, Expect);
        return read with
        {
            Facts =
            [
                new StepFact(CoreTexts.ApisRequestLabel.With(), ApiTarget.RequestLine(address)),
                new StepFact(CoreTexts.ApisStatusLabel.With(), response.Status.ToString(CultureInfo.InvariantCulture)),
                .. read.Facts,
            ],
        };
    }

    // The request as written, before a run fills it: the API's base URL, the path and the query.
    private string Written()
    {
        string query = string.Join('&', Query.Select(parameter => $"{parameter.Key}={parameter.Value}"));
        return "GET " + Api.BaseUrl.AbsoluteUri + Path.TrimStart('/') + (query.Length > 0 ? "?" + query : string.Empty);
    }

    // Where a redirect pointed, said without a user, a query or a fragment, which may hold what the
    // API meant for a browser alone; it is never followed.
    private ApiException Redirected(ApiException refused, Uri address)
    {
        TextValue named = new("api", Api.Name);
        TextValue path = new("path", address.AbsolutePath);
        Phrase what = refused.Location is { IsAbsoluteUri: true } location
            ? CoreTexts.ApisRedirected.With(named, path, new TextValue("location", $"{location.Scheme}://{location.Authority}{location.AbsolutePath}"))
            : CoreTexts.ApisRedirectedNowhere.With(named, path, new TextValue("status", refused.Status ?? 0));
        return new ApiException(what, CoreTexts.ApisRedirectedHint.With(), refused) { Api = Api.Name, Status = refused.Status, RequestId = refused.RequestId };
    }
}
