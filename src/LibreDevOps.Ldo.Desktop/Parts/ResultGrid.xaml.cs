using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// A table of results, as the Hunting page and a runbook's step show it: headings that sort, rows
/// that scroll under them, each column as wide as its words, and the whole scrolling sideways. A
/// cell takes the keyboard's focus: the arrow keys go from cell to cell, Enter opens the row's page
/// where it has one, and the page using the table gives the cells their menu.
/// </summary>
public sealed partial class ResultGrid : UserControl
{
    /// <summary>The property behind <see cref="Table" />.</summary>
    public static readonly DependencyProperty TableProperty = DependencyProperty.Register(
        nameof(Table), typeof(ResultGridViewModel), typeof(ResultGrid), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="Owner" />.</summary>
    public static readonly DependencyProperty OwnerProperty = DependencyProperty.Register(
        nameof(Owner), typeof(object), typeof(ResultGrid), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="CellMenu" />.</summary>
    public static readonly DependencyProperty CellMenuProperty = DependencyProperty.Register(
        nameof(CellMenu), typeof(ContextMenu), typeof(ResultGrid), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="OpenCommand" />.</summary>
    public static readonly DependencyProperty OpenCommandProperty = DependencyProperty.Register(
        nameof(OpenCommand), typeof(ICommand), typeof(ResultGrid), new PropertyMetadata(null));

    /// <summary>The property behind <see cref="WheelPassesOn" />.</summary>
    public static readonly DependencyProperty WheelPassesOnProperty = DependencyProperty.Register(
        nameof(WheelPassesOn), typeof(bool), typeof(ResultGrid), new PropertyMetadata(false));

    /// <summary>Makes the table.</summary>
    public ResultGrid() => InitializeComponent();

    /// <summary>The table to draw; nothing is drawn when null.</summary>
    public ResultGridViewModel? Table
    {
        get => (ResultGridViewModel?)GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    /// <summary>The page the table is on, whose commands the cells' menu calls: it is each cell's tag, where the menu finds it.</summary>
    public object? Owner
    {
        get => GetValue(OwnerProperty);
        set => SetValue(OwnerProperty, value);
    }

    /// <summary>The menu a cell opens, its data the owner and its target the cell; none when null.</summary>
    public ContextMenu? CellMenu
    {
        get => (ContextMenu?)GetValue(CellMenuProperty);
        set => SetValue(CellMenuProperty, value);
    }

    /// <summary>What Enter on a cell does, given the cell: opening its row's page; nothing when null.</summary>
    public ICommand? OpenCommand
    {
        get => (ICommand?)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    /// <summary>
    /// Whether a turn of the mouse wheel that the table's rows can't use scrolls the page the table
    /// is on: true inside a page that scrolls. Rows that scroll down keep a turn they can use.
    /// </summary>
    public bool WheelPassesOn
    {
        get => (bool)GetValue(WheelPassesOnProperty);
        set => SetValue(WheelPassesOnProperty, value);
    }

    /// <summary>Opens the page a cell's row leads to, as Enter on the cell does, when the open command can.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>True when the command ran.</returns>
    public bool Open(ResultCell? cell)
    {
        if (cell is null || OpenCommand is not { } open || !open.CanExecute(cell))
        {
            return false;
        }

        open.Execute(cell);
        return true;
    }

    // The cell a press landed in: its text, or what holds the text.
    private static TextBlock? CellAt(DependencyObject? source)
    {
        for (DependencyObject? at = source; at is not null; at = at is Visual ? VisualTreeHelper.GetParent(at) : LogicalTreeHelper.GetParent(at))
        {
            if (at is TextBlock { DataContext: ResultCell } cell)
            {
                return cell;
            }
        }

        return null;
    }

    // A cell the keyboard comes to chooses its row: the one the button beside the table opens.
    private void OnCellFocused(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is FrameworkElement { DataContext: ResultCell cell })
        {
            Table?.Choose(cell);
        }
    }

    // Where rows lead to pages, a press on a cell, with either button, gives it the focus, and so
    // chooses its row before its menu opens. Where they do not, as on Hunting, a press leaves the
    // focus where it was, as before the table was shared: the query editor keeps Ctrl+Enter, and a
    // cell cut off at the edge is not scrolled into view under the pointer.
    private void OnPressed(object sender, MouseButtonEventArgs e)
    {
        if (Table is { HasLinks: true })
        {
            CellAt(e.OriginalSource as DependencyObject)?.Focus();
        }
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.OriginalSource is FrameworkElement { DataContext: ResultCell cell })
        {
            e.Handled = Open(cell);
        }
    }
}
