using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Indicators;

/// <summary>
/// The Indicators page: the tenant's custom indicators of compromise in Defender for Endpoint, as
/// <c>ldo xdr indicators</c> lists them, the newest first, narrowed by type and by words typed, with
/// those expired or expiring within a week flagged. Choose one to see the rest of it. It only reads.
/// </summary>
public sealed partial class IndicatorsPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(IndicatorsPageViewModel));
    private readonly IndicatorReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private IReadOnlyList<Indicator> all = [];

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public IndicatorsPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("indicators", AppTexts.IndicatorsName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Indicators;
        this.clock = clock;
        this.copy = copy;
        Types = Choice.Siblings(
            new Choice(-1, AppTexts.IndicatorsTypeAll.Format()) { IsChosen = true },
            new Choice(1, AppTexts.IndicatorsTypeFiles.Format()),
            new Choice(2, AppTexts.IndicatorsTypeAddresses.Format()),
            new Choice(3, AppTexts.IndicatorsTypeDomains.Format()),
            new Choice(4, AppTexts.IndicatorsTypeUrls.Format()),
            new Choice(5, AppTexts.IndicatorsTypeCertificates.Format()));
        CountText = AppTexts.IndicatorsNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteIndicators.Format(), Name, this, ReadCommand),
    ];

    /// <summary>Which types are shown.</summary>
    public IReadOnlyList<Choice> Types { get; }

    /// <summary>Words every indicator shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The indicators shown.</summary>
    public ObservableCollection<IndicatorRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are indicators to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The indicator chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial IndicatorRowViewModel? Selected { get; private set; }

    /// <summary>Whether an indicator is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many were read, what they do, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether indicators are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the indicators could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads every indicator the sign-in can see.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr indicators");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            all = await reader.ReadAsync(cancellationToken);
            Show();
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            WarningText = string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChooseType(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return;
        }

        foreach (Choice type in Types)
        {
            type.IsChosen = ReferenceEquals(type, choice);
        }

        Show();
    }

    /// <summary>Chooses an indicator to see the rest of it, or closes it when it is chosen again.</summary>
    /// <param name="row">The indicator.</param>
    [RelayCommand]
    private void Choose(IndicatorRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen indicator's value on the clipboard.</summary>
    [RelayCommand]
    private void CopyValue()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Value)
                ? new ToastEventArgs(AppTexts.IndicatorsValueCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    // Shows what was read through the type and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        DateTimeOffset now = clock.GetUtcNow();
        int kind = Types.First(choice => choice.IsChosen).Value;
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? chosen = Selected?.Id;
        List<IndicatorRowViewModel> rows = [.. all.Select(indicator => new IndicatorRowViewModel(indicator, now, clock.LocalTimeZone))];
        Rows.Clear();
        foreach (IndicatorRowViewModel row in rows.Where(row => (kind < 0 || row.Kind == kind) && words.All(row.Holds)))
        {
            Rows.Add(row);
        }

        Selected = Rows.FirstOrDefault(row => row.Id == chosen);
        HasRows = Rows.Count > 0;
        CountText = AppTexts.IndicatorsCount.FormatCount(
            rows.Count,
            new TextValue("block", rows.Count(row => row.ActionKey == "BLOCK")),
            new TextValue("allow", rows.Count(row => row.ActionKey == "ALLOW")),
            new TextValue("expired", rows.Count(row => row.IsExpired)),
            new TextValue("shown", Rows.Count));
        int soon = rows.Count(row => row.ExpiresSoon);
        Mark = soon > 0 ? PageMark.Attention : PageMark.None;
        MarkText = soon > 0 ? AppTexts.IndicatorsMark.FormatCount(soon) : string.Empty;
    }
}
