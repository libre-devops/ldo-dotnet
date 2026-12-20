using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>One note in the corner, which goes by itself unless it tells of a failure or is held.</summary>
public sealed partial class ToastViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>What a screen reader says for its close button, naming the note.</summary>
    public string CloseName => AppTexts.SpokenCloseNote.Format(new TextValue("text", Text));

    /// <summary>What a screen reader says for its Open button, naming the note.</summary>
    public string OpenName => AppTexts.SpokenOpenNote.Format(new TextValue("text", Text));

    /// <summary>What a screen reader says for its Undo button, naming the note.</summary>
    public string UndoName => AppTexts.SpokenUndoNote.Format(new TextValue("text", Text));

    private readonly Action<ToastViewModel> close;
    private readonly Action<ToastViewModel> held;
    private readonly Action<string>? open;
    private readonly string? opens;
    private readonly ICommand? undo;

    internal ToastViewModel(ToastEventArgs note, Action<ToastViewModel> close, Action<ToastViewModel> held, Action<string>? open)
    {
        Text = note.Text;
        IsFailure = note.IsFailure;
        Stays = note.Stays;
        opens = note.Opens;
        undo = note.Undo;
        this.close = close;
        this.held = held;
        this.open = open;

        // Its Undo is off once what it tells of can no longer be undone, as when another thing was since.
        if (undo is not null)
        {
            undo.CanExecuteChanged += (_, _) => UndoCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Whether it has an Open button: it is about a page, and the window can show pages.</summary>
    public bool CanOpen => opens is not null && open is not null;

    /// <summary>Whether it has an Undo button: what it tells of can be undone, from the page as well.</summary>
    public bool CanUndo => undo is not null;

    /// <summary>What it says.</summary>
    public string Text { get; }

    /// <summary>Whether it tells of a failure.</summary>
    public bool IsFailure { get; }

    /// <summary>Whether it waits to be closed.</summary>
    public bool Stays { get; }

    /// <summary>Whether the pointer is on it: it stays while it is.</summary>
    [ObservableProperty]
    public partial bool IsPointedAt { get; set; }

    /// <summary>Whether the keyboard focus is in it: it stays while it is.</summary>
    [ObservableProperty]
    public partial bool HasFocus { get; set; }

    /// <summary>Whether something is holding it.</summary>
    public bool IsHeld => IsPointedAt || HasFocus;

    partial void OnIsPointedAtChanged(bool value) => held(this);

    partial void OnHasFocusChanged(bool value) => held(this);

    [RelayCommand]
    private void Close() => close(this);

    // Shows the page it is about, and goes: it has done what it was for.
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open()
    {
        open!(opens!);
        close(this);
    }

    // Undoes what it tells of, and goes.
    [RelayCommand(CanExecute = nameof(MayUndo))]
    private void Undo()
    {
        undo!.Execute(null);
        close(this);
    }

    private bool MayUndo() => undo?.CanExecute(null) == true;
}
