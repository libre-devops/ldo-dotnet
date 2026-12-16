using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>The PIM page: the roles a person can activate and the ones that are active, with a filter.</summary>
public sealed partial class PimPageViewModel : PageViewModel
{
    private readonly IReadOnlyList<PimRoleRowViewModel> all;

    /// <summary>Makes the page over a set of roles.</summary>
    /// <param name="roles">Every role, in the order the table shows them.</param>
    /// <param name="clock">Tells the time, for how long an active role has left.</param>
    public PimPageViewModel(IReadOnlyList<PimRole> roles, TimeProvider clock)
        : base("pim", AppTexts.PimName.Format())
    {
        DateTimeOffset now = clock.GetUtcNow();
        all = [.. roles.Select(role => new PimRoleRowViewModel(role, now))];
        Rows = new ObservableCollection<PimRoleRowViewModel>(all);
        EligibleText = AppTexts.PimCountEligible.FormatCount(all.Count(row => !row.IsActive));
        ActiveText = AppTexts.PimCountActive.FormatCount(all.Count(row => row.IsActive));
        FilterText = string.Empty;
        PlanText = string.Empty;
    }

    /// <summary>The roles the filter lets through.</summary>
    public ObservableCollection<PimRoleRowViewModel> Rows { get; }

    /// <summary>How many roles can be activated, in words.</summary>
    public string EligibleText { get; }

    /// <summary>How many roles are active, in words.</summary>
    public string ActiveText { get; }

    /// <summary>What the person typed in the filter box. A role stays when its name, its area or its scope holds the text.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; }

    /// <summary>What the action last asked for would do, or nothing when none has been asked for.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPlan))]
    public partial string PlanText { get; set; }

    /// <summary>Whether there is a dry run to show.</summary>
    public bool HasPlan => PlanText.Length > 0;

    partial void OnFilterTextChanged(string value)
    {
        string wanted = value.Trim();
        Rows.Clear();
        foreach (PimRoleRowViewModel row in all)
        {
            if (wanted.Length == 0 || Holds(row.Role, wanted) || Holds(row.Scope, wanted) || Holds(row.AreaText, wanted))
            {
                Rows.Add(row);
            }
        }
    }

    private static bool Holds(string text, string wanted) => text.Contains(wanted, StringComparison.OrdinalIgnoreCase);

    // Until the engine can send a change, the action only says what it would do, as a run of
    // the command line tool without its write flag does.
    [RelayCommand]
    private void ShowPlan(PimRoleRowViewModel row)
    {
        TextEntry plan = row.IsActive ? AppTexts.PimPlanDeactivate : AppTexts.PimPlanActivate;
        PlanText = plan.Format(new TextValue("role", row.Role), new TextValue("scope", row.Scope));
    }

    [RelayCommand]
    private void DismissPlan() => PlanText = string.Empty;
}
