using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The note on one of the person's own runbooks copied from a team runbook, said once the team's
/// has changed since or has been removed, until it is dismissed. There is one for each runbook,
/// shared by its run page in every profile and by the builder with it open, so dismissed on one it
/// goes from all (<see cref="CopiedRunbooks" />).
/// </summary>
public sealed partial class CopyNoteViewModel : ObservableObject
{
    private readonly Func<bool> dismiss;

    /// <summary>Makes a note that says nothing yet.</summary>
    /// <param name="dismiss">Keeps it dismissed, and says whether it could.</param>
    internal CopyNoteViewModel(Func<bool> dismiss) => this.dismiss = dismiss;

    /// <summary>What it says, such as "Copied from Daily checks, which has changed since.", or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShown))]
    public partial string Text { get; private set; } = string.Empty;

    /// <summary>Whether it says anything.</summary>
    public bool IsShown => Text.Length > 0;

    /// <summary>What Dismiss does, as its tip.</summary>
    [ObservableProperty]
    public partial string DismissTip { get; private set; } = string.Empty;

    /// <summary>Why it couldn't be dismissed, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string Problem { get; private set; } = string.Empty;

    /// <summary>Whether it couldn't be dismissed.</summary>
    public bool HasProblem => Problem.Length > 0;

    /// <summary>Says this, in place of what it said.</summary>
    /// <param name="text">What it says, or empty.</param>
    /// <param name="tip">What Dismiss does.</param>
    internal void Say(string text, string tip)
    {
        Text = text;
        DismissTip = tip;
        Problem = string.Empty;
    }

    [RelayCommand]
    private void Dismiss()
    {
        if (!dismiss())
        {
            Problem = AppTexts.RunsCopiedNotKept.Format();
        }
    }
}
