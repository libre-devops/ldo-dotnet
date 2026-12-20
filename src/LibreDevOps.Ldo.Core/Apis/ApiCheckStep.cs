using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// A step of the setup check for one API the settings file names: whether the password or token it
/// is signed in to with is set, read from the store, changing nothing and sending nothing. One that
/// isn't set fails, saying where to set it.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="apis">The APIs, whose store it reads.</param>
/// <param name="api">The API.</param>
public sealed class ApiCheckStep(string id, Phrase name, Phrase purpose, HttpApis apis, HttpApi api)
    : RunbookStep(id, StepKind.Query, name, purpose, [])
{
    /// <summary>The API it checks.</summary>
    public HttpApi Api { get; } = api;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan => Facts();

    /// <inheritdoc />
    /// <exception cref="AuthException">No password or token is set for the API.</exception>
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        TextValue named = new("api", Api.Name);
        if (!Api.TakesSecret)
        {
            return Task.FromResult(new StepOutcome(CoreTexts.ApisCheckNoAuth.With(named), Facts()));
        }

        bool basic = Api.Auth == ApiAuth.Basic;
        return apis.IsSet(Api)
            ? Task.FromResult(new StepOutcome((basic ? CoreTexts.ApisCheckPassword : CoreTexts.ApisCheckToken).With(named), Facts()))
            : throw new AuthException((basic ? CoreTexts.ApisNoPassword : CoreTexts.ApisNoToken).With(named), CoreTexts.ApisNoSecretHint.With());
    }

    private List<StepFact> Facts() =>
    [
        new StepFact(CoreTexts.ApisApiLabel.With(), $"{Api.Name}, {Api.BaseUrl.AbsoluteUri}"),
        new StepFact(CoreTexts.ApisAuthLabel.With(), Api.AuthWords),
    ];
}
