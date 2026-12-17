using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>The diagnostics page: the requests the app has sent, newest first, and what each was, to copy as curl.</summary>
public sealed partial class DiagnosticsPageViewModel : PageViewModel
{
    /// <inheritdoc />
    public override RailPlace Place => RailPlace.App;

    private readonly DiagnosticsRecorder recorder;
    private readonly Func<string, bool> copy;
    private readonly UiThread page = new();

    // The requests the person has had on screen: a failure among them is not news.
    private HashSet<RecordedExchange> looked = new(ReferenceEqualityComparer.Instance);

    /// <summary>The list of requests.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRequests), nameof(HasNoRequests))]
    private IReadOnlyList<RequestRow> requests = [];

    /// <summary>The request chosen, shown in full.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    [NotifyCanExecuteChangedFor(nameof(CopyCurlCommand))]
    private RequestRow? selected;

    /// <summary>What became of the last copy, or nothing.</summary>
    [ObservableProperty]
    private string copiedText = string.Empty;

    /// <summary>How many requests there are and how many failed, for the status bar.</summary>
    [ObservableProperty]
    private string countText = string.Empty;

    private readonly TimeProvider? clock;

    /// <summary>Makes the page.</summary>
    /// <param name="recorder">Keeps the requests; the page shows each as it is recorded.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="clock">The app's clock, whose time zone the requests' times are shown in; UTC when null.</param>
    public DiagnosticsPageViewModel(DiagnosticsRecorder recorder, Func<string, bool> copy, TimeProvider? clock = null)
        : base("diagnostics", AppTexts.DiagnosticsName.Format())
    {
        this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
        this.clock = clock;
        recorder.Recorded += (_, _) => page.Run(Refresh);
        Refresh();
    }

    /// <summary>Whether any request has been sent.</summary>
    public bool HasRequests => Requests.Count > 0;

    /// <summary>Whether none has.</summary>
    public bool HasNoRequests => Requests.Count == 0;

    /// <summary>Whether a request is chosen.</summary>
    public bool HasSelected => Selected is not null;

    // The choice stays on the request chosen as new ones come; with none chosen, the newest is.
    private void Refresh()
    {
        RecordedExchange? chosen = Selected?.Recorded;
        TimeZoneInfo zone = clock?.LocalTimeZone ?? TimeZoneInfo.Utc;
        Requests = [.. recorder.Exchanges.Select(recorded => new RequestRow(recorded, zone))];
        Selected = Requests.FirstOrDefault(row => ReferenceEquals(row.Recorded, chosen)) ?? (Requests.Count > 0 ? Requests[0] : null);
        Count();
    }

    // On show, everything listed has been seen; a failure that came while the page was away is marked in the rail until it is.
    private void Count()
    {
        if (IsShown)
        {
            looked = new HashSet<RecordedExchange>(Requests.Select(row => row.Recorded), ReferenceEqualityComparer.Instance);
        }
        else
        {
            looked.IntersectWith(Requests.Select(row => row.Recorded));
        }

        int failed = Requests.Count(row => row.Failed);
        int unseen = Requests.Count(row => row.Failed && !looked.Contains(row.Recorded));
        CountText = failed == 0
            ? AppTexts.DiagnosticsCount.FormatCount(Requests.Count)
            : AppTexts.DiagnosticsCountFailed.FormatCount(Requests.Count, new TextValue("failed", failed));
        Mark = unseen > 0 ? PageMark.Problem : PageMark.None;
        MarkText = unseen > 0 ? AppTexts.DiagnosticsUnseen.FormatCount(unseen) : string.Empty;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e?.PropertyName == nameof(IsShown) && IsShown)
        {
            Count();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelected))]
    private void CopyCurl()
    {
        if (Selected is { } row)
        {
            CopiedText = copy(CurlText.Of(row.Exchange)) ? AppTexts.DiagnosticsCopied.Format() : AppTexts.DiagnosticsCopyFailed.Format();
        }
    }
}
