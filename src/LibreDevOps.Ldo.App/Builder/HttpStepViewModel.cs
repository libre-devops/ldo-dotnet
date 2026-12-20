using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step that sends a GET request to an API the settings file names: the API picked from those
/// it names, never typed; the path under its base URL and the query's parameters, which may name
/// the runbook's inputs as placeholders, but never a note; where the list is in the response, the
/// fields shown, and what it expects.
/// </summary>
public sealed partial class HttpStepViewModel : BuilderStepViewModel, IRunTextStep
{
    // What the runbook asks for at Run that a request may name, and its notes, which it may not.
    private IReadOnlyList<string> asked = [];
    private IReadOnlyList<string> notes = [];

    /// <summary>Makes the step: a new one takes the settings file's API when it names only one, and expects anything.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="http">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public HttpStepViewModel(string id, HttpStepSettings? http = null, string? purpose = null)
        : base(StepBlock.Of("http"), id, http?.Basics.Name, purpose)
    {
        Api = http?.Api ?? string.Empty;
        Path = http?.Path ?? string.Empty;
        Rows = http?.Rows ?? string.Empty;
        Columns = http?.Columns is { } columns ? string.Join(", ", columns) : string.Empty;
        ApiField = Picked(new PickField(
            "BuilderHttpApi",
            AppTexts.BuilderHttpApi.Format(),
            [],
            option => string.Equals(option.Value, Api, StringComparison.Ordinal),
            () => Api,
            option => Api = option.Value,
            new PickWords(AppTexts.BuilderPickApiMissing, AppTexts.BuilderPickApisNone, AppTexts.BuilderPickApisNone, AppTexts.BuilderPickApiPrompt)));
        ApiField.TakesTheOnlyOne = http is null;
        Expect = Watched(new ChoiceRow(Expects(), ApiExpects.Name(http?.Expect ?? ApiExpect.Anything) ?? "any", AppTexts.BuilderExpect.Format()));
        Parameters.CollectionChanged += OnParametersChanged;
        foreach ((string name, string value) in http?.Query ?? [])
        {
            Parameters.Add(new HttpParameterViewModel(name, value));
        }
    }

    /// <summary>The API, picked from those the settings file names.</summary>
    public PickField ApiField { get; }

    /// <summary>The API's id, as the settings file names it.</summary>
    [ObservableProperty]
    public partial string Api { get; set; }

    /// <summary>The path under the API's base URL, with placeholders.</summary>
    [ObservableProperty]
    public partial string Path { get; set; }

    /// <summary>The query's parameters, in order.</summary>
    public ObservableCollection<HttpParameterViewModel> Parameters { get; } = [];

    /// <summary>Where the list is in the response, such as data.items; empty when the response is the list.</summary>
    [ObservableProperty]
    public partial string Rows { get; set; }

    /// <summary>The fields of each row shown, separated by commas; empty for the first row's own.</summary>
    [ObservableProperty]
    public partial string Columns { get; set; }

    /// <summary>What it expects of the rows.</summary>
    public ChoiceRow Expect { get; }

    /// <summary>The placeholders the path and the query can use: the runbook's inputs but its notes, {date} and {runbook}.</summary>
    public string PlaceholdersText => JiraStepText.Placeholders(asked);

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            if (Api.Length == 0)
            {
                return AppTexts.BuilderHttpNoApi.Format();
            }

            TextValue api = new("api", ApiField.Chosen?.Text ?? Api);
            string path = Path.Trim();
            return Joined(
                path.Length > 0 ? AppTexts.BuilderHttpSummary.Format(new TextValue("path", path), api) : AppTexts.BuilderHttpSummaryNoPath.Format(api),
                ExpectWords(Expect.Value));
        }
    }

    /// <inheritdoc />
    public void Ask(string runbook, IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        string[] plain = [.. inputs.Where(input => input.Kind != RunInputKind.Note).Select(input => input.Name)];
        string[] noted = [.. inputs.Where(input => input.Kind == RunInputKind.Note).Select(input => input.Name)];
        if (!plain.SequenceEqual(asked, StringComparer.Ordinal) || !noted.SequenceEqual(notes, StringComparer.Ordinal))
        {
            asked = plain;
            notes = noted;
            OnPropertyChanged(nameof(PlaceholdersText));
        }
    }

    /// <inheritdoc />
    public override string? Problem()
    {
        if (Api.Length == 0)
        {
            return Numbered(AppTexts.BuilderProblemHttpApi);
        }

        string path = Path.Trim();
        if (!ApiTarget.IsPath(path))
        {
            return Numbered(AppTexts.BuilderProblemHttpPath);
        }

        if ((Noted(AppTexts.BuilderHttpPath, path) ?? JiraStepText.Unknown(Number, AppTexts.BuilderHttpPath, path, asked)) is { } said)
        {
            return said;
        }

        return Parameter() ?? Listed();
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        List<KeyValuePair<string, string>> query = [.. Parameters.Where(parameter => !parameter.IsBlank).Select(parameter => new KeyValuePair<string, string>(parameter.Name.Trim(), parameter.Value))];
        IReadOnlyList<string> columns = ColumnsWritten();
        return new HttpStepSettings(
            basics,
            Api,
            Path.Trim(),
            query.Count > 0 ? query : null,
            Rows.Trim() is { Length: > 0 } rows ? rows : null,
            columns.Count > 0 ? columns : null,
            Expect.Value == "any" ? ApiExpect.Anything : ApiExpects.FromName(Expect.Value));
    }

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ApiField.List = lists.Apis;
    }

    // A query has at most as many parameters as a request may send.
    private bool CanAddParameter() => Parameters.Count < ApiTarget.MostParameters;

    [RelayCommand(CanExecute = nameof(CanAddParameter))]
    private void AddParameter() => Parameters.Add(new HttpParameterViewModel());

    [RelayCommand]
    private void RemoveParameter(HttpParameterViewModel? parameter)
    {
        if (parameter is not null)
        {
            _ = Parameters.Remove(parameter);
        }
    }

    // What stops a save in the query: a parameter with no name, a name that can't be sent or is
    // there twice, or a value that can't be sent or names what the runbook doesn't have. A
    // parameter with nothing in it is left out.
    private string? Parameter()
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (HttpParameterViewModel parameter in Parameters.Where(parameter => !parameter.IsBlank))
        {
            string name = parameter.Name.Trim();
            TextValue named = new("name", name);
            string? problem = name.Length == 0 ? AppTexts.BuilderProblemHttpParamEmpty.Format(new TextValue("number", Number), new TextValue("place", parameter.Number))
                : !ApiTarget.IsQueryName(name) ? AppTexts.BuilderProblemHttpParamName.Format(new TextValue("number", Number), named)
                : !seen.Add(name) ? AppTexts.BuilderProblemHttpParamTwice.Format(new TextValue("number", Number), named)
                : !ApiTarget.IsQueryValue(parameter.Value) ? AppTexts.BuilderProblemHttpParamValue.Format(new TextValue("number", Number), named)
                : Noted(AppTexts.BuilderHttpQuery, parameter.Value) ?? JiraStepText.Unknown(Number, AppTexts.BuilderHttpQuery, parameter.Value, asked);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    // What stops a save in where the rows are and the columns shown.
    private string? Listed()
    {
        if (Rows.Trim() is { Length: > 0 } rows && !ApiRows.IsField(rows))
        {
            return Numbered(AppTexts.BuilderProblemHttpRows);
        }

        IReadOnlyList<string> columns = ColumnsWritten();
        return columns.Count > ApiRows.MostColumns || columns.Any(column => !ApiRows.IsColumn(column)) || columns.Distinct(StringComparer.Ordinal).Count() < columns.Count
            ? Numbered(AppTexts.BuilderProblemHttpColumns)
            : null;
    }

    // A note never goes into a request: its address is kept in the API's logs.
    private string? Noted(TextEntry field, string text) => RunText.Names(text).FirstOrDefault(name => notes.Contains(name, StringComparer.Ordinal)) is { } note
        ? AppTexts.BuilderProblemHttpNote.Format(new TextValue("number", Number), new TextValue("field", field.Format()), new TextValue("placeholder", RunText.Placeholder(note)))
        : null;

    // The columns as written, each trimmed, the empty left out.
    private IReadOnlyList<string> ColumnsWritten() =>
        [.. Columns.Split(',').Select(column => column.Trim()).Where(column => column.Length > 0)];

    private void OnParametersChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (HttpParameterViewModel added in e.NewItems?.OfType<HttpParameterViewModel>() ?? [])
        {
            added.PropertyChanged += OnParameterChanged;
        }

        foreach (HttpParameterViewModel removed in e.OldItems?.OfType<HttpParameterViewModel>() ?? [])
        {
            removed.PropertyChanged -= OnParameterChanged;
        }

        for (int place = 0; place < Parameters.Count; place++)
        {
            Parameters[place].Number = place + 1;
        }

        AddParameterCommand.NotifyCanExecuteChanged();
        Touch();
    }

    private void OnParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(HttpParameterViewModel.Name) or nameof(HttpParameterViewModel.Value))
        {
            Touch();
        }
    }

    partial void OnApiChanged(string value)
    {
        Touch();
        ApiField?.Refresh();
    }

    partial void OnPathChanged(string value) => Touch();

    partial void OnRowsChanged(string value) => Touch();

    partial void OnColumnsChanged(string value) => Touch();
}
