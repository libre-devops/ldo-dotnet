using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// For a pick box whose value is a setting of a runbook, such as a role or a workspace: while it
/// is closed, the keys that would change its value out of sight (Up, Down, Left, Right, Home, End,
/// Page Up, Page Down, and a letter typed) open its list instead. A letter typed is passed on to the
/// open list, which moves to the first choice it starts; Enter takes the choice, Esc leaves the
/// value as it was. Without this, a closed box takes the next choice at a key press, unseen.
/// </summary>
public static class ClosedPick
{
    /// <summary>Whether a closed box opens its list at a key that would change its value.</summary>
    public static readonly DependencyProperty OpensListProperty = DependencyProperty.RegisterAttached(
        "OpensList", typeof(bool), typeof(ClosedPick), new PropertyMetadata(false, OnOpensListChanged));

    private static readonly Key[] Moves = [Key.Up, Key.Down, Key.Left, Key.Right, Key.Home, Key.End, Key.PageUp, Key.PageDown];

    /// <summary>Whether a closed box opens its list at a key that would change its value.</summary>
    /// <param name="box">The box.</param>
    /// <returns>True when it does.</returns>
    public static bool GetOpensList(DependencyObject box)
    {
        ArgumentNullException.ThrowIfNull(box);
        return (bool)box.GetValue(OpensListProperty);
    }

    /// <summary>Sets whether a closed box opens its list at a key that would change its value.</summary>
    /// <param name="box">The box.</param>
    /// <param name="value">True to open it.</param>
    public static void SetOpensList(DependencyObject box, bool value)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.SetValue(OpensListProperty, value);
    }

    /// <summary>Whether a key pressed on a box opens its list in place of the key's own action: a key that would change the value of a closed box.</summary>
    /// <param name="key">The key; with Alt held, the key Windows gives as the system key.</param>
    /// <param name="modifiers">The modifier keys held: with Alt or Ctrl, the box does as it always does (Alt+Down opens it).</param>
    /// <param name="open">Whether the list is open already, where the keys move through it without taking a choice.</param>
    /// <param name="editable">Whether the box is one to type in, which keeps its keys.</param>
    /// <returns>True when the list opens.</returns>
    public static bool Opens(Key key, ModifierKeys modifiers, bool open, bool editable) =>
        !open && !editable && (modifiers & (ModifierKeys.Alt | ModifierKeys.Control)) == ModifierKeys.None && Moves.Contains(key);

    /// <summary>Whether text typed on a box opens its list: on a closed box, any letter, which the open list then moves to without taking it.</summary>
    /// <param name="text">The text typed.</param>
    /// <param name="open">Whether the list is open already.</param>
    /// <param name="editable">Whether the box is one to type in.</param>
    /// <returns>True when the list opens.</returns>
    public static bool OpensOn(string? text, bool open, bool editable) =>
        !open && !editable && !string.IsNullOrEmpty(text) && !text.All(char.IsControl);

    private static void OnOpensListChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is ComboBox box)
        {
            box.PreviewKeyDown -= OnKeyDown;
            box.PreviewTextInput -= OnTextInput;
            if (e.NewValue is true)
            {
                box.PreviewKeyDown += OnKeyDown;
                box.PreviewTextInput += OnTextInput;
            }
        }
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (!e.Handled && sender is ComboBox box && Opens(e.Key == Key.System ? e.SystemKey : e.Key, e.KeyboardDevice.Modifiers, box.IsDropDownOpen, box.IsEditable))
        {
            box.SetCurrentValue(ComboBox.IsDropDownOpenProperty, true);
            e.Handled = true;
        }
    }

    // The letter opens the list, then is typed again once the list is open: WPF moves a list that
    // opens to the value held, which would undo a move made by the letter as it opened. Typed again
    // at the same priority, it comes before any key pressed after it. Open, the list moves to the
    // first choice the letter starts without taking it.
    private static void OnTextInput(object sender, TextCompositionEventArgs e)
    {
        if (e.Handled || sender is not ComboBox box || !OpensOn(e.Text, box.IsDropDownOpen, box.IsEditable))
        {
            return;
        }

        box.SetCurrentValue(ComboBox.IsDropDownOpenProperty, true);
        e.Handled = true;
        string text = e.Text;
        _ = box.Dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
        {
            if (box.IsDropDownOpen)
            {
                _ = TextCompositionManager.StartComposition(new TextComposition(InputManager.Current, box, text));
            }
        });
    }
}
