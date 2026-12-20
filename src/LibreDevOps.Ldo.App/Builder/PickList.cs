using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// What the profile has of one kind, such as its eligible roles, read once when a step first wants
/// it and shared by every step that picks from it. A read that failed is tried again the next time
/// a step wants it. A list the app knows without asking a service, such as its own profiles, is
/// made with <see cref="Known" />: it is never read.
/// </summary>
public sealed partial class PickList : ObservableObject
{
    private readonly Func<CancellationToken, Task<PickRead>> read;
    private Task? reading;

    /// <summary>Makes the list, read when first wanted.</summary>
    /// <param name="read">Reads what can be picked.</param>
    public PickList(Func<CancellationToken, Task<PickRead>> read) => this.read = read ?? throw new ArgumentNullException(nameof(read));

    /// <summary>Makes a list the app knows already, so nothing is read and there is nothing to refresh.</summary>
    /// <param name="options">What can be picked, in order.</param>
    /// <returns>The list, read.</returns>
    public static PickList Known(IReadOnlyList<PickOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        PickList list = new(_ => Task.FromResult(new PickRead(options))) { IsKnown = true, IsRead = true, IsWhole = true, reading = Task.CompletedTask };
        foreach (PickOption option in options)
        {
            list.Options.Add(option);
        }

        return list;
    }

    /// <summary>Said once it has been read again, so each step's choices follow.</summary>
    public event EventHandler? Read;

    /// <summary>Whether the app knows it without asking a service: it is never read, so it offers no refresh.</summary>
    public bool IsKnown { get; private init; }

    /// <summary>What can be picked, as last read.</summary>
    public ObservableCollection<PickOption> Options { get; } = [];

    /// <summary>Whether it has been read at least once.</summary>
    public bool IsRead { get; private set; }

    /// <summary>
    /// Whether the last read gave all of it. When part could not be read (the Azure roles, say)
    /// the list is short, and a value it lacks cannot be said to be missing.
    /// </summary>
    public bool IsWhole { get; private set; }

    /// <summary>Whether it is being read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(HasStatus))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why it, or part of it, could not be read; empty when it was.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(HasStatus))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>What to say under the list: that it is loading, or what could not be read.</summary>
    public string StatusText => IsLoading ? AppTexts.BuilderPickLoading.Format() : ProblemText;

    /// <summary>Whether there is anything to say under the list.</summary>
    public bool HasStatus => StatusText.Length > 0;

    /// <summary>
    /// Starts the first read, if none has started: every step that wants it shares it. A read that
    /// ended without the list, as before the person signed in, is started again.
    /// </summary>
    /// <returns>The read.</returns>
    public Task WantAsync() => reading is null || (reading.IsCompleted && !IsRead) ? reading = ReadAsync() : reading;

    /// <summary>
    /// Reads it again when a step has wanted it and it could not be read, or only in part: called
    /// once the person has signed in, so nobody has to press Refresh on each list.
    /// </summary>
    /// <returns>The read, or one already ended when there is nothing to read again.</returns>
    public Task AgainAsync() => !IsKnown && reading is { IsCompleted: true } && !(IsRead && IsWhole) ? reading = ReadAsync() : reading ?? Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync() => reading = ReadAsync();

    private bool CanRefresh() => !IsLoading && !IsKnown;

    private async Task ReadAsync()
    {
        IsLoading = true;
        ProblemText = string.Empty;
        try
        {
            PickRead got = await read(CancellationToken.None);
            Options.Clear();
            foreach (PickOption option in got.Options)
            {
                Options.Add(option);
            }

            ProblemText = got.Warning ?? string.Empty;
            IsRead = true;
            IsWhole = got.Warning is null;
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            ProblemText = AppTexts.BuilderPickFailed.Format(new TextValue("problem", string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>())));
        }
        finally
        {
            IsLoading = false;
            Read?.Invoke(this, EventArgs.Empty);
        }
    }
}
