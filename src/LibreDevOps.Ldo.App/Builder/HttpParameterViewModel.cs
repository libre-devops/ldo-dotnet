using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One parameter of an HTTP request step's query, on its card: a name, and a value that may name the runbook's inputs.</summary>
public sealed partial class HttpParameterViewModel : ObservableObject
{
    /// <summary>Makes the parameter.</summary>
    /// <param name="name">Its name, as written.</param>
    /// <param name="value">Its value, as written.</param>
    public HttpParameterViewModel(string name = "", string value = "")
    {
        Name = name ?? string.Empty;
        Value = value ?? string.Empty;
    }

    /// <summary>Its name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveName), nameof(Said))]
    public partial string Name { get; set; }

    /// <summary>Its value, with placeholders.</summary>
    [ObservableProperty]
    public partial string Value { get; set; }

    /// <summary>Its place in the query, from 1.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemoveName), nameof(Said))]
    public partial int Number { get; set; }

    /// <summary>Whether it holds nothing at all, so it isn't written.</summary>
    public bool IsBlank => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Value);

    /// <summary>What a screen reader says for its Remove button, naming it.</summary>
    public string RemoveName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderRemove.Format()), new TextValue("item", Said));

    /// <summary>The parameter in words: its name, or its place while it has none.</summary>
    public string Said => Name.Trim() is { Length: > 0 } named ? named : AppTexts.BuilderHttpParamUnnamed.Format(new TextValue("number", Number));

    /// <summary>What a screen reader says of the line: the parameter's name, or its place while it has none.</summary>
    /// <returns>The parameter in words.</returns>
    public override string ToString() => Said;
}
