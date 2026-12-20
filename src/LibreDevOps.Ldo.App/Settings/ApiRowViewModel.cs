using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// One API on the Settings page: its name, base URL and sign-in, whether its password or token is
/// set, and the form that sets it. What is typed comes in once, through Save, goes into the store,
/// and is never kept, shown or put in a message.
/// </summary>
public sealed partial class ApiRowViewModel : ObservableObject
{
    private readonly HttpApi api;
    private readonly HttpApis apis;

    /// <summary>Makes the row. It reads nothing from the store until <see cref="Refresh" />.</summary>
    /// <param name="api">The API.</param>
    /// <param name="apis">The APIs, which keep and forget its password or token.</param>
    public ApiRowViewModel(HttpApi api, HttpApis apis)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.apis = apis ?? throw new ArgumentNullException(nameof(apis));
    }

    /// <summary>The API's name.</summary>
    public string Name => api.Name;

    /// <summary>The API's base URL, as text to show.</summary>
    public string Address => api.BaseUrl.AbsoluteUri;

    /// <summary>How it is signed in to, in words.</summary>
    public string AuthText => api.Auth switch
    {
        ApiAuth.Basic => AppTexts.SettingsApiBasic.Format(new TextValue("user", api.User ?? string.Empty)),
        ApiAuth.Bearer => AppTexts.SettingsApiBearer.Format(),
        ApiAuth.None or _ => AppTexts.SettingsApiNoAuth.Format(),
    };

    /// <summary>Whether it takes a password or token, so the row has the buttons to set one.</summary>
    public bool TakesSecret => api.TakesSecret;

    /// <summary>Whether its password or token is kept, as the store said when last asked; null before it is asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(HasState))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial bool? IsSet { get; private set; }

    /// <summary>Whether its password or token is set, in words; empty for one that takes none, or before the store is asked.</summary>
    public string StateText => (TakesSecret, IsSet, Bearer) switch
    {
        (false, _, _) or (_, null, _) => string.Empty,
        (_, true, true) => AppTexts.SettingsApiTokenSet.Format(),
        (_, true, false) => AppTexts.SettingsApiPasswordSet.Format(),
        (_, false, true) => AppTexts.SettingsApiTokenNotSet.Format(),
        (_, false, false) => AppTexts.SettingsApiPasswordNotSet.Format(),
    };

    /// <summary>Whether there is a state to show.</summary>
    public bool HasState => StateText.Length > 0;

    /// <summary>Whether the form for its password or token is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowing))]
    public partial bool IsEditing { get; private set; }

    /// <summary>Whether its buttons show: not while its form is open.</summary>
    public bool IsShowing => TakesSecret && !IsEditing;

    /// <summary>What went wrong with the last save or removal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>Whether there is a problem to show.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>The words on the button that opens the form: Set password... or Set token....</summary>
    public string SetText => (Bearer ? AppTexts.SettingsApiSetToken : AppTexts.SettingsApiSetPassword).Format();

    /// <summary>What a screen reader says for the button that opens the form, naming the API.</summary>
    public string SetSpoken => (Bearer ? AppTexts.SettingsApiSetTokenSpoken : AppTexts.SettingsApiSetPasswordSpoken).Format(new TextValue("api", Name));

    /// <summary>The words on the button that forgets it.</summary>
    public string RemoveText => (Bearer ? AppTexts.SettingsApiRemoveToken : AppTexts.SettingsApiRemovePassword).Format();

    /// <summary>What a screen reader says for the button that forgets it, naming the API.</summary>
    public string RemoveSpoken => (Bearer ? AppTexts.SettingsApiRemoveTokenSpoken : AppTexts.SettingsApiRemovePasswordSpoken).Format(new TextValue("api", Name));

    /// <summary>The label of the form's box: Password or Token.</summary>
    public string SecretLabel => (Bearer ? AppTexts.SettingsApiToken : AppTexts.SettingsApiPassword).Format();

    /// <summary>What a screen reader says for the form's Save button, naming the API.</summary>
    public string SaveSpoken => (Bearer ? AppTexts.SettingsApiSaveTokenSpoken : AppTexts.SettingsApiSavePasswordSpoken).Format(new TextValue("api", Name));

    /// <summary>What a screen reader says for the form's Cancel button, naming the API.</summary>
    public string CancelSpoken => AppTexts.SettingsApiCancelSpoken.Format(new TextValue("api", Name));

    private bool Bearer => api.Auth == ApiAuth.Bearer;

    /// <summary>What a screen reader says of the line: the API's name.</summary>
    /// <returns>The API's name.</returns>
    public override string ToString() => Name;

    /// <summary>Asks the store whether its password or token is kept. Only once the app has started: the store is never read before.</summary>
    public void Refresh()
    {
        if (TakesSecret)
        {
            IsSet = apis.IsSet(api);
        }
    }

    [RelayCommand]
    private void Set()
    {
        ProblemText = string.Empty;
        IsEditing = TakesSecret;
    }

    // What the person typed comes here once, from the form's password box, which is cleared as it
    // is handed over: it goes into the store and nowhere else, and no message says it.
    [RelayCommand]
    private void Save(string? secret)
    {
        string trimmed = secret?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            ProblemText = (Bearer ? AppTexts.SettingsApiTokenEmpty : AppTexts.SettingsApiPasswordEmpty).Format();
            return;
        }

        if (!HttpApis.IsSecret(trimmed))
        {
            ProblemText = (Bearer ? AppTexts.SettingsApiTokenBad : AppTexts.SettingsApiPasswordBad).Format();
            return;
        }

        try
        {
            apis.Keep(api, trimmed);
            (ProblemText, IsEditing, IsSet) = (string.Empty, false, true);
        }
        catch (LdoException failed)
        {
            ProblemText = Failed(failed);
        }
    }

    [RelayCommand]
    private void Cancel() => (ProblemText, IsEditing) = (string.Empty, false);

    private bool CanRemove() => IsSet is true;

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove()
    {
        try
        {
            apis.Forget(api);
            (ProblemText, IsSet) = (string.Empty, false);
        }
        catch (LdoException failed)
        {
            ProblemText = Failed(failed);
        }
    }

    private static string Failed(LdoException failed) =>
        AppTexts.SettingsApiStoreFailed.Format(new TextValue("problem", Problem.From(failed).Text));
}
