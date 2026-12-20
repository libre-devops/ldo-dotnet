using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// One thing a runbook asks for on its page before it runs, such as the device to look at: typed
/// in, checked as it is typed, and said wrong in words beside it.
/// </summary>
public sealed partial class RunInputViewModel : ObservableObject
{
    // Null while the field is made, so its first, empty text tells no one.
    private readonly Action? changed;

    /// <summary>Makes the field for one thing a runbook asks for.</summary>
    /// <param name="input">What it asks for.</param>
    /// <param name="changed">Called when what is typed changes, so the page can tell whether it may run.</param>
    public RunInputViewModel(RunInput input, Action changed)
    {
        ArgumentNullException.ThrowIfNull(input);
        Input = input;
        Label = Optional(input, KindName(input.Kind));
        Hint = KindHint(input.Kind).Format();
        Text = string.Empty;
        this.changed = changed;
    }

    /// <summary>What it asks for.</summary>
    public RunInput Input { get; }

    /// <summary>The name the hunts call it, as the field's label shows it.</summary>
    public string Name => Input.Name;

    /// <summary>What kind of thing it is, and whether it may be left empty, such as "Device" or "IP address, optional".</summary>
    public string Label { get; }

    /// <summary>What goes in it, with an example, shown in the field while it is empty.</summary>
    public string Hint { get; }

    /// <summary>Whether it is a note, several lines of the person's own words: its box takes line breaks, and grows with them.</summary>
    public bool IsNote => Input.Kind == RunInputKind.Note;

    /// <summary>What is typed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem))]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string Text { get; set; }

    /// <summary>Whether a run may start with what is typed: it is one of its kind, or it is empty and may be.</summary>
    public bool IsReady => Input.Check(Text) is not null || (Input.Optional && string.IsNullOrWhiteSpace(Text));

    /// <summary>What is wrong with what is typed, or empty while it is fine or nothing is typed yet.</summary>
    public string Problem => string.IsNullOrWhiteSpace(Text) || IsReady ? string.Empty : KindProblem(Input.Kind).Format();

    /// <summary>Whether something typed is not one of its kind.</summary>
    public bool HasProblem => Problem.Length > 0;

    /// <summary>What a screen reader says for it as a line of a list: its name and kind.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.RunsInputSpoken.Format(new TextValue("name", Name), new TextValue("kind", Label));

    /// <summary>The words for a kind of thing a runbook asks for, such as "Device".</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The words.</returns>
    public static string KindName(RunInputKind kind) => (kind switch
    {
        RunInputKind.Device => AppTexts.RunsInputDevice,
        RunInputKind.User => AppTexts.RunsInputUser,
        RunInputKind.Ip => AppTexts.RunsInputIp,
        RunInputKind.Incident => AppTexts.RunsInputIncident,
        RunInputKind.Hash => AppTexts.RunsInputHash,
        RunInputKind.Note => AppTexts.RunsInputNote,
        RunInputKind.Text or _ => AppTexts.RunsInputText,
    }).Format();

    // "Device", or "IP address, optional".
    private static string Optional(RunInput input, string kind) =>
        input.Optional ? AppTexts.RunsInputOptional.Format(new TextValue("kind", kind)) : kind;

    private static TextEntry KindHint(RunInputKind kind) => kind switch
    {
        RunInputKind.Device => AppTexts.RunsInputDeviceHint,
        RunInputKind.User => AppTexts.RunsInputUserHint,
        RunInputKind.Ip => AppTexts.RunsInputIpHint,
        RunInputKind.Incident => AppTexts.RunsInputIncidentHint,
        RunInputKind.Hash => AppTexts.RunsInputHashHint,
        RunInputKind.Note => AppTexts.RunsInputNoteHint,
        RunInputKind.Text or _ => AppTexts.RunsInputTextHint,
    };

    private static TextEntry KindProblem(RunInputKind kind) => kind switch
    {
        RunInputKind.Device => AppTexts.RunsInputDeviceProblem,
        RunInputKind.User => AppTexts.RunsInputUserProblem,
        RunInputKind.Ip => AppTexts.RunsInputIpProblem,
        RunInputKind.Incident => AppTexts.RunsInputIncidentProblem,
        RunInputKind.Hash => AppTexts.RunsInputHashProblem,
        RunInputKind.Note => AppTexts.RunsInputNoteProblem,
        RunInputKind.Text or _ => AppTexts.RunsInputTextProblem,
    };

    partial void OnTextChanged(string value) => changed?.Invoke();
}
