using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// What the profile has of one kind, such as its eligible roles, read once when a step first wants
/// it and shared by every step that picks from it.
/// </summary>
public sealed partial class PickList : ObservableObject
{
    private readonly Func<CancellationToken, Task<PickRead>> read;
    private Task? reading;

    /// <summary>Makes the list, read when first wanted.</summary>
    /// <param name="read">Reads what can be picked.</param>
    public PickList(Func<CancellationToken, Task<PickRead>> read) => this.read = read ?? throw new ArgumentNullException(nameof(read));

    /// <summary>Said once it has been read again, so each step's choices follow.</summary>
    public event EventHandler? Read;

    /// <summary>What can be picked, as last read.</summary>
    public ObservableCollection<PickOption> Options { get; } = [];

    /// <summary>Whether it has been read at least once.</summary>
    public bool IsRead { get; private set; }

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

    /// <summary>Starts the first read, if none has started: every step that wants it shares it.</summary>
    /// <returns>The read.</returns>
    public Task WantAsync() => reading ??= ReadAsync();

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync() => reading = ReadAsync();

    private bool CanRefresh() => !IsLoading;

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
