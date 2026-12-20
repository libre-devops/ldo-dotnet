using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The words of the HTTP request step and of the APIs it reads: its card in the builder, its step on a run, and the APIs part of Settings.</summary>
public static partial class AppTexts
{
    /// <summary>The name of an HTTP request step that has none of its own.</summary>
    public static readonly TextEntry StepHttpName = new("step.http.name", "HTTP request");

    /// <summary>What an HTTP request step is for, when it doesn't say.</summary>
    public static readonly TextEntry StepHttpPurpose = new("step.http.purpose", "Sends a GET request to an API and lists the rows in the response. Read-only.");

    /// <summary>A step's API isn't in the settings file, as on a computer whose settings file doesn't name it.</summary>
    public static readonly TextEntry StepNoApi = new("step.no.api", "The API {api} isn't in the settings file.");

    /// <summary>What to do about an API that isn't in the settings file.</summary>
    public static readonly TextEntry StepNoApiHint = new("step.no.api.hint", "Add it under apis in the settings file (see docs/settings.md), or select another API on the step in the builder.");

    /// <summary>A step's API, when the settings file doesn't name it.</summary>
    public static readonly TextEntry StepNoApiValue = new("step.no.api.value", "{api} (not in the settings file)");

    /// <summary>Label: the API an HTTP request step reads.</summary>
    public static readonly TextEntry BuilderHttpApi = new("builder.http.api", "API", kind: TextKind.Label);

    /// <summary>Label: the path under the API's base URL.</summary>
    public static readonly TextEntry BuilderHttpPath = new("builder.http.path", "Path", kind: TextKind.Label);

    /// <summary>An example path, in the box while it is empty.</summary>
    public static readonly TextEntry BuilderHttpPathHint = new("builder.http.path.hint", "v1/changes");

    /// <summary>What the path box is for.</summary>
    public static readonly TextEntry BuilderHttpPathTip = new("builder.http.path.tip", "The path under the API's base URL; it can use the runbook's inputs as placeholders.");

    /// <summary>Label: the query's parameters.</summary>
    public static readonly TextEntry BuilderHttpQuery = new("builder.http.query", "Query parameters", kind: TextKind.Label);

    /// <summary>What a query parameter's boxes are for.</summary>
    public static readonly TextEntry BuilderHttpQueryTip = new("builder.http.query.tip", "Each parameter is added to the URL, its value escaped; a value can use the runbook's inputs as placeholders.");

    /// <summary>What a screen reader says for a query parameter's name box.</summary>
    public static readonly TextEntry BuilderHttpParamName = new("builder.http.param.name", "Parameter name");

    /// <summary>An example parameter name, in the box while it is empty.</summary>
    public static readonly TextEntry BuilderHttpParamNameHint = new("builder.http.param.name.hint", "site");

    /// <summary>What a screen reader says for a query parameter's value box.</summary>
    public static readonly TextEntry BuilderHttpParamValue = new("builder.http.param.value", "Parameter value");

    /// <summary>An example parameter value, in the box while it is empty.</summary>
    public static readonly TextEntry BuilderHttpParamValueHint = new("builder.http.param.value.hint", "LON");

    /// <summary>The button that adds a query parameter.</summary>
    public static readonly TextEntry BuilderHttpParamAdd = new("builder.http.param.add", "Add parameter");

    /// <summary>A query parameter, as a screen reader names it on its Remove button: its name, or this while it has none.</summary>
    public static readonly TextEntry BuilderHttpParamUnnamed = new("builder.http.param.unnamed", "parameter {number}");

    /// <summary>Label: where the rows are in the response.</summary>
    public static readonly TextEntry BuilderHttpRows = new("builder.http.rows", "Rows", kind: TextKind.Label);

    /// <summary>What the rows box says while it is empty.</summary>
    public static readonly TextEntry BuilderHttpRowsHint = new("builder.http.rows.hint", "Optional");

    /// <summary>What the rows box is for.</summary>
    public static readonly TextEntry BuilderHttpRowsTip = new("builder.http.rows.tip", "Where the list is in the response, such as data.items; leave empty when the response is the list.");

    /// <summary>Label: the fields of each row shown.</summary>
    public static readonly TextEntry BuilderHttpColumns = new("builder.http.columns", "Columns", kind: TextKind.Label);

    /// <summary>What the columns box says while it is empty.</summary>
    public static readonly TextEntry BuilderHttpColumnsHint = new("builder.http.columns.hint", "Optional");

    /// <summary>What the columns box is for.</summary>
    public static readonly TextEntry BuilderHttpColumnsTip = new("builder.http.columns.tip", "The fields to show, separated by commas, such as id, title, owner.name; leave empty for the first row's own fields.");

    /// <summary>An HTTP request card's summary: the path and the API.</summary>
    public static readonly TextEntry BuilderHttpSummary = new("builder.http.summary", "GET {path} from {api}");

    /// <summary>An HTTP request card's summary before it has a path.</summary>
    public static readonly TextEntry BuilderHttpSummaryNoPath = new("builder.http.summary.no.path", "GET from {api}");

    /// <summary>An HTTP request card's summary before it has an API.</summary>
    public static readonly TextEntry BuilderHttpNoApi = new("builder.http.no.api", "No API selected");

    /// <summary>What the API list's box says while nothing is picked.</summary>
    public static readonly TextEntry BuilderPickApiPrompt = new("builder.pick.api.prompt", "Select an API");

    /// <summary>The settings file names no APIs.</summary>
    public static readonly TextEntry BuilderPickApisNone = new("builder.pick.apis.none", "No APIs in the settings file. Add one under apis (see docs/settings.md).");

    /// <summary>A step's API that the settings file doesn't name.</summary>
    public static readonly TextEntry BuilderPickApiMissing = new("builder.pick.api.missing", "Not in the settings file");

    /// <summary>An HTTP request step with no API.</summary>
    public static readonly TextEntry BuilderProblemHttpApi = new("builder.problem.http.api", "Step {number}: Select an API.");

    /// <summary>An HTTP request step whose path can't be sent.</summary>
    public static readonly TextEntry BuilderProblemHttpPath = new("builder.problem.http.path", "Step {number}: Path must be a path under the API's base URL, such as v1/changes, without .., //, a backslash, ? or #.");

    /// <summary>An HTTP request step with a query parameter whose name can't be sent.</summary>
    public static readonly TextEntry BuilderProblemHttpParamName = new("builder.problem.http.param.name", "Step {number}: Query parameter {name} can't be used. Use letters, digits, dots, hyphens and underscores, and send keys and tokens as the API's sign-in.");

    /// <summary>An HTTP request step with a query parameter with no name.</summary>
    public static readonly TextEntry BuilderProblemHttpParamEmpty = new("builder.problem.http.param.empty", "Step {number}: Query parameter {place} needs a name.");

    /// <summary>An HTTP request step with a query parameter named twice.</summary>
    public static readonly TextEntry BuilderProblemHttpParamTwice = new("builder.problem.http.param.twice", "Step {number}: Query parameter {name} is there twice.");

    /// <summary>An HTTP request step with a query parameter whose value can't be sent.</summary>
    public static readonly TextEntry BuilderProblemHttpParamValue = new("builder.problem.http.param.value", "Step {number}: The value of {name} must be one line of up to 1,000 characters.");

    /// <summary>An HTTP request step that puts a note in its request.</summary>
    public static readonly TextEntry BuilderProblemHttpNote = new("builder.problem.http.note", "Step {number}: {field} can't use {placeholder}, which is a note. A note goes only in a Jira comment or description.");

    /// <summary>An HTTP request step whose rows can't be found by what is written.</summary>
    public static readonly TextEntry BuilderProblemHttpRows = new("builder.problem.http.rows", "Step {number}: Rows must be one line of up to 200 characters, such as data.items.");

    /// <summary>An HTTP request step whose columns can't be used.</summary>
    public static readonly TextEntry BuilderProblemHttpColumns = new("builder.problem.http.columns", "Step {number}: Columns must be up to 12 field names, separated by commas, each used once.");

    /// <summary>The name of the setup check's step for one API.</summary>
    public static readonly TextEntry SetupApiName = new("runbook.setup.api.name", "{api} API");

    /// <summary>What the setup check's step for one API does.</summary>
    public static readonly TextEntry SetupApiPurpose = new("runbook.setup.api.purpose", "Checks that the API's password or token is set, without sending a request. Read-only.");

    /// <summary>The Settings part for the APIs an HTTP request step can read.</summary>
    public static readonly TextEntry SettingsApisHeading = new("settings.apis", "apis", kind: TextKind.Label);

    /// <summary>The settings file names no APIs.</summary>
    public static readonly TextEntry SettingsApisNone = new("settings.apis.none", "No APIs. To use an HTTP request step, add an API under apis in the settings file (see docs/settings.md).");

    /// <summary>The apis table couldn't be used.</summary>
    public static readonly TextEntry SettingsApisProblem = new("settings.apis.problem", "Couldn't read the APIs: {problem}");

    /// <summary>Where a password or token is kept.</summary>
    public static readonly TextEntry SettingsApisWhere = new("settings.apis.where", "Passwords and tokens are stored in Windows Credential Manager, never in the settings file, and sent only to the API's own base URL.");

    /// <summary>An API signed in to with a user and a password.</summary>
    public static readonly TextEntry SettingsApiBasic = new("settings.api.basic", "Basic, as {user}");

    /// <summary>An API signed in to with a token.</summary>
    public static readonly TextEntry SettingsApiBearer = new("settings.api.bearer", "Bearer token");

    /// <summary>An API with no sign-in.</summary>
    public static readonly TextEntry SettingsApiNoAuth = new("settings.api.no.auth", "No sign-in");

    /// <summary>A password is kept for an API.</summary>
    public static readonly TextEntry SettingsApiPasswordSet = new("settings.api.password.set", "Password set");

    /// <summary>No password is kept for an API.</summary>
    public static readonly TextEntry SettingsApiPasswordNotSet = new("settings.api.password.not.set", "No password set");

    /// <summary>A token is kept for an API.</summary>
    public static readonly TextEntry SettingsApiTokenSet = new("settings.api.token.set", "Token set");

    /// <summary>No token is kept for an API.</summary>
    public static readonly TextEntry SettingsApiTokenNotSet = new("settings.api.token.not.set", "No token set");

    /// <summary>The button that opens the form for an API's password.</summary>
    public static readonly TextEntry SettingsApiSetPassword = new("settings.api.set.password", "Set password...");

    /// <summary>The button that opens the form for an API's token.</summary>
    public static readonly TextEntry SettingsApiSetToken = new("settings.api.set.token", "Set token...");

    /// <summary>What a screen reader says for an API's Set password... button.</summary>
    public static readonly TextEntry SettingsApiSetPasswordSpoken = new("settings.api.set.password.spoken", "Set password: {api}");

    /// <summary>What a screen reader says for an API's Set token... button.</summary>
    public static readonly TextEntry SettingsApiSetTokenSpoken = new("settings.api.set.token.spoken", "Set token: {api}");

    /// <summary>What a screen reader says for an API's Remove password button.</summary>
    public static readonly TextEntry SettingsApiRemovePasswordSpoken = new("settings.api.remove.password.spoken", "Remove password: {api}");

    /// <summary>What a screen reader says for an API's Remove token button.</summary>
    public static readonly TextEntry SettingsApiRemoveTokenSpoken = new("settings.api.remove.token.spoken", "Remove token: {api}");

    /// <summary>The button that forgets an API's password.</summary>
    public static readonly TextEntry SettingsApiRemovePassword = new("settings.api.remove.password", "Remove password");

    /// <summary>The button that forgets an API's token.</summary>
    public static readonly TextEntry SettingsApiRemoveToken = new("settings.api.remove.token", "Remove token");

    /// <summary>Label: the password box.</summary>
    public static readonly TextEntry SettingsApiPassword = new("settings.api.password", "Password");

    /// <summary>Label: the token box.</summary>
    public static readonly TextEntry SettingsApiToken = new("settings.api.token", "Token");

    /// <summary>The button that stores what was typed.</summary>
    public static readonly TextEntry SettingsApiSave = new("settings.api.save", "Save");

    /// <summary>The button that closes the form, storing nothing.</summary>
    public static readonly TextEntry SettingsApiCancel = new("settings.api.cancel", "Cancel");

    /// <summary>What a screen reader says for the Save button of an API's password form.</summary>
    public static readonly TextEntry SettingsApiSavePasswordSpoken = new("settings.api.save.password.spoken", "Save password: {api}");

    /// <summary>What a screen reader says for the Save button of an API's token form.</summary>
    public static readonly TextEntry SettingsApiSaveTokenSpoken = new("settings.api.save.token.spoken", "Save token: {api}");

    /// <summary>What a screen reader says for the Cancel button of an API's form.</summary>
    public static readonly TextEntry SettingsApiCancelSpoken = new("settings.api.cancel.spoken", "Cancel: {api}");

    /// <summary>Save pressed with no password typed.</summary>
    public static readonly TextEntry SettingsApiPasswordEmpty = new("settings.api.password.empty", "Enter the password.");

    /// <summary>Save pressed with no token typed.</summary>
    public static readonly TextEntry SettingsApiTokenEmpty = new("settings.api.token.empty", "Enter the token.");

    /// <summary>A password that can't be stored as typed.</summary>
    public static readonly TextEntry SettingsApiPasswordBad = new("settings.api.password.bad", "Couldn't save the password: enter it on one line.");

    /// <summary>A token that can't be stored as typed.</summary>
    public static readonly TextEntry SettingsApiTokenBad = new("settings.api.token.bad", "Couldn't save the token: enter it on one line.");

    /// <summary>The store couldn't be used.</summary>
    public static readonly TextEntry SettingsApiStoreFailed = new("settings.api.store.failed", "Couldn't use Windows Credential Manager: {problem}");
}
