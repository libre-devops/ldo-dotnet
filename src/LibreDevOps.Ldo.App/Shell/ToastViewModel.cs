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

    private readonly Action<ToastViewModel> close;
    private readonly Action<ToastViewModel> held;

    internal ToastViewModel(ToastEventArgs note, Action<ToastViewModel> close, Action<ToastViewModel> held)
    {
        Text = note.Text;
        IsFailure = note.IsFailure;
        Stays = note.Stays;
        this.close = close;
        this.held = held;
    }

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
}
