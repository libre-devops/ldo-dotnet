using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>The diagnostics page: the requests the app has sent, newest first, and what each was, to copy as curl.</summary>
public sealed partial class DiagnosticsPageViewModel : PageViewModel
{
    private readonly DiagnosticsRecorder recorder;
    private readonly Func<string, bool> copy;
    private readonly UiThread page = new();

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

    /// <summary>Makes the page.</summary>
    /// <param name="recorder">Keeps the requests; the page shows each as it is recorded.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public DiagnosticsPageViewModel(DiagnosticsRecorder recorder, Func<string, bool> copy)
        : base("diagnostics", AppTexts.DiagnosticsName.Format())
    {
        this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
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
        Requests = [.. recorder.Exchanges.Select(recorded => new RequestRow(recorded))];
        Selected = Requests.FirstOrDefault(row => ReferenceEquals(row.Recorded, chosen)) ?? (Requests.Count > 0 ? Requests[0] : null);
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
