using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Tests.Shell;

/// <summary>How the scripted credential answers an ask for a token.</summary>
public enum TokenAnswer
{
    /// <summary>A token, as the made-up tenant gives one.</summary>
    Fine,

    /// <summary>Not signed in: the person has to.</summary>
    NeedsPerson,

    /// <summary>Signed in before, and Entra ID wants the person again.</summary>
    Lapsed,

    /// <summary>Signing in cannot work as things are.</summary>
    Broken,
}

/// <summary>A credential told how to answer: signing in makes it fine, signing out makes it want the person.</summary>
internal sealed class ScriptedCredentials(TimeProvider clock, string me, TokenAnswer answer) : ICredentialFactory
{
    public TokenAnswer Answer { get; set; } = answer;

    public int SignIns { get; private set; }

    /// <summary>When set, a sign-in waits for it as it waits for a person in a browser, and ends when it is cancelled.</summary>
    public TaskCompletionSource? Waits { get; set; }

    public IProfileCredential Create(TenantProfile profile) => new Credential(this, new DemoCredentials(clock, me).Create(profile), profile.TenantId);

    private sealed class Credential(ScriptedCredentials script, IProfileCredential fine, string tenant) : IProfileCredential
    {
        public Task<AccessToken> GetTokenAsync(string scope, CancellationToken cancellationToken) => script.Answer switch
        {
            TokenAnswer.NeedsPerson => throw new SignInNeededException(CloudTexts.SignInNeeded.With(new TextValue("tenant", tenant))) { TenantId = tenant, Scope = scope },
            TokenAnswer.Lapsed => throw new SignInNeededException(CloudTexts.SignInLapsed.With(new TextValue("tenant", tenant), new TextValue("reason", "a password changed"))) { TenantId = tenant, Scope = scope, EntraCode = "AADSTS50173" },
            TokenAnswer.Broken => throw new ConfigException(CloudTexts.SignInNeeded.With(new TextValue("tenant", "nowhere"))),
            TokenAnswer.Fine => fine.GetTokenAsync(scope, cancellationToken),
            _ => throw new InvalidOperationException(script.Answer.ToString()),
        };

        public async Task SignInAsync(string scope, CancellationToken cancellationToken)
        {
            if (script.Waits is { } waits)
            {
                await waits.Task.WaitAsync(cancellationToken);
            }

            script.SignIns++;
            script.Answer = TokenAnswer.Fine;
        }

        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            script.Answer = TokenAnswer.NeedsPerson;
            return Task.CompletedTask;
        }
    }
}
