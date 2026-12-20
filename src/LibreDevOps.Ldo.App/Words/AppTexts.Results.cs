using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>
/// The app's own sentences. This part: a table of results, as the Hunting page and a runbook's
/// step show it, and the links a step's results lead to.
/// </summary>
public static partial class AppTexts
{
    /// <summary>How many rows the find box leaves.</summary>
    public static readonly TextEntry ResultsShown = new("results.shown", "{shown} of {count} rows shown", kind: TextKind.Label);

    /// <summary>A heading's tooltip.</summary>
    public static readonly TextEntry ResultsSortTip = new("results.sort.tip", "Sort by this column (click again to reverse)");

    /// <summary>Under a table that shows only its first rows.</summary>
    public static readonly TextEntry ResultsFirst = new("results.first", "Showing the first {shown} of {count} rows. Copy or save the table to get every row.");

    /// <summary>The find box's hint.</summary>
    public static readonly TextEntry ResultsFind = new("results.find", "Find in results");

    /// <summary>The button that saves the table.</summary>
    public static readonly TextEntry ResultsSave = new("results.save", "Save as CSV...");

    /// <summary>The table was saved.</summary>
    public static readonly TextEntry ResultsSaved = new("results.saved", "Saved {count} row as CSV.", "Saved {count} rows as CSV.");

    /// <summary>The file could not be written.</summary>
    public static readonly TextEntry ResultsSaveFailed = new("results.save.failed", "Couldn't save the file. Choose another location.");

    /// <summary>A cell's menu: copy its value.</summary>
    public static readonly TextEntry ResultsCopyValue = new("results.copy.value", "Copy value");

    /// <summary>A value copied.</summary>
    public static readonly TextEntry ResultsValueCopied = new("results.value.copied", "Value copied.");

    /// <summary>The clipboard was busy.</summary>
    public static readonly TextEntry ResultsCopyFailed = new("results.copy.failed", "Couldn't copy: the clipboard is in use. Try again.");

    /// <summary>The button and menu item that open a row's page, such as an incident's, where the step named the product.</summary>
    public static readonly TextEntry ResultsOpenIn = new("results.open.in", "Open in {place}");

    /// <summary>The button and menu item that open a row's page, where the step named no product.</summary>
    public static readonly TextEntry ResultsOpenRow = new("results.open.row", "Open link");

    /// <summary>How to open a row's page, under a table whose rows lead somewhere.</summary>
    public static readonly TextEntry ResultsOpenTip = new("results.open.tip", "To open a row's page, select the row and press Enter, or right-click it.");

    /// <summary>The button that opens what a fact leads to, such as a Jira issue.</summary>
    public static readonly TextEntry ResultsOpenLink = new("results.open.link", "Open {name}");

    /// <summary>What a screen reader calls a button that opens a page in the browser.</summary>
    public static readonly TextEntry ResultsLeaves = new("results.leaves", "{action} (opens in browser)");

    /// <summary>A link button's menu, and a row's whose page it leads to: copy its address.</summary>
    public static readonly TextEntry ResultsCopyLink = new("results.copy.link", "Copy link");

    /// <summary>A link's address copied.</summary>
    public static readonly TextEntry ResultsLinkCopied = new("results.link.copied", "Link copied.");

    /// <summary>The browser did not open a page.</summary>
    public static readonly TextEntry ResultsNotOpened = new("results.not.opened", "Couldn't open {name} in the browser. Right-click the button to copy its link.");

    /// <summary>The browser did not open a row's page.</summary>
    public static readonly TextEntry ResultsRowNotOpened = new("results.row.not.opened", "Couldn't open the row's page in the browser. Right-click the row to copy its link.");
}
