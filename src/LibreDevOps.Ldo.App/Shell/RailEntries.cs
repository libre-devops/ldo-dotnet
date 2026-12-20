using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>One line of the rail: a section's name, a page, or a group of runbooks.</summary>
public abstract partial class RailEntry : ObservableObject
{
    /// <summary>How far in it sits: 0 at the edge, 1 inside a group, 2 inside a folder.</summary>
    public int Depth { get; init; }

    /// <summary>The room before it, for its depth.</summary>
    public double Indent => Depth * 14.0;

    /// <summary>What its menu offers, in order; nothing for a line with no menu.</summary>
    public IReadOnlyList<RailMenuAction> Menu { get; protected init; } = [];

    /// <summary>Whether it has a menu.</summary>
    public bool HasMenu => Menu.Count > 0;

    /// <summary>Whether a runbook being dragged over it would go somewhere if dropped there.</summary>
    [ObservableProperty]
    public partial bool IsDropTarget { get; set; }
}

/// <summary>A section's name, such as Runbooks.</summary>
/// <param name="title">The name.</param>
public sealed class RailSectionEntry(string title) : RailEntry
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>The name.</summary>
    public string Title { get; } = title;
}

/// <summary>One thing a line's menu offers.</summary>
/// <param name="Header">What it says.</param>
/// <param name="Command">What it does.</param>
public sealed record RailMenuAction(string Header, ICommand Command)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Header;
}

/// <summary>A page on the rail, which shows it when chosen.</summary>
public sealed partial class RailPageEntry : RailEntry
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Page.Name;

    internal RailPageEntry(PageViewModel page, RailViewModel rail, string? folder, bool isPinned, bool? isOpen)
    {
        Page = page;
        Folder = folder;
        IsPinned = isPinned;
        IsOpen = isOpen;
        bool runbook = page.Place is RailPlace.TeamRunbook or RailPlace.OwnRunbook;
        CanPin = runbook && !isPinned;
        CanUnpin = runbook && isPinned;
        CanFile = page.Place == RailPlace.OwnRunbook;
        ShowCommand = new RelayCommand(() => rail.Show(page));
        ToggleCommand = new RelayCommand(() => rail.Toggle(RailLayout.MineKey));
        PinCommand = new RelayCommand(() => rail.Pin(page.Id));
        UnpinCommand = new RelayCommand(() => rail.Unpin(page.Id));
        OutOfFolderCommand = new RelayCommand(() => rail.OutOfFolder(page.Id));
        Menu = MenuFor(page.Id, rail);
    }

    /// <summary>The page.</summary>
    public PageViewModel Page { get; }

    /// <summary>The folder it is in, or null.</summary>
    public string? Folder { get; }

    /// <summary>Whether it is in a folder.</summary>
    public bool IsInFolder => Folder is not null;

    /// <summary>Whether it is pinned to the top.</summary>
    public bool IsPinned { get; }

    /// <summary>Whether it is a runbook that can be pinned.</summary>
    public bool CanPin { get; }

    /// <summary>Whether it is a pinned runbook that can be unpinned.</summary>
    public bool CanUnpin { get; }

    /// <summary>Whether it is the person's own runbook, which can go in a folder.</summary>
    public bool CanFile { get; }

    /// <summary>Whether the runbooks under it are shown, for the My runbooks page; null for a page with none under it.</summary>
    public bool? IsOpen { get; }

    /// <summary>Whether it has runbooks under it to open or close.</summary>
    public bool HasChevron => IsOpen is not null;

    /// <summary>What a screen reader says for its chevron, naming the page whose runbooks it opens or closes.</summary>
    public string ToggleName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.RailToggle.Format()), new TextValue("item", Page.Name));

    /// <summary>Whether it is the page on show.</summary>
    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    /// <summary>Shows the page.</summary>
    public ICommand ShowCommand { get; }

    /// <summary>Opens or closes the runbooks under it.</summary>
    public ICommand ToggleCommand { get; }

    /// <summary>Pins it to the top.</summary>
    public ICommand PinCommand { get; }

    /// <summary>Unpins it.</summary>
    public ICommand UnpinCommand { get; }

    /// <summary>Takes it out of its folder.</summary>
    public ICommand OutOfFolderCommand { get; }

    // Pin or unpin for any runbook; for the person's own, edit, copy, each other folder, a new one,
    // out of its own, and delete; a new folder for My runbooks.
    private List<RailMenuAction> MenuFor(string page, RailViewModel rail)
    {
        List<RailMenuAction> menu = [];
        if (Page.Place == RailPlace.OwnRunbooks)
        {
            menu.Add(new RailMenuAction(AppTexts.RailAddFolder.Format(), new RelayCommand(rail.AddFolder)));
        }

        if (CanFile)
        {
            menu.Add(new RailMenuAction(AppTexts.RailEdit.Format(), new RelayCommand(() => rail.Edit(page, askDelete: false))));
            menu.Add(new RailMenuAction(AppTexts.RailCopy.Format(), new RelayCommand(() => rail.Copy(page))));
        }

        if (CanPin)
        {
            menu.Add(new RailMenuAction(AppTexts.RailPin.Format(), PinCommand));
        }

        if (CanUnpin)
        {
            menu.Add(new RailMenuAction(AppTexts.RailUnpin.Format(), UnpinCommand));
        }

        if (!CanFile)
        {
            return menu;
        }

        foreach (string name in rail.Folders.Where(name => name != Folder))
        {
            menu.Add(new RailMenuAction(AppTexts.RailMoveTo.Format(new TextValue("name", name)), new RelayCommand(() => rail.MoveTo(page, name))));
        }

        menu.Add(new RailMenuAction(AppTexts.RailNewFolder.Format(), new RelayCommand(() => rail.NewFolder(page))));
        if (Folder is { } folder)
        {
            menu.Add(new RailMenuAction(AppTexts.RailOutOfFolder.Format(new TextValue("name", folder)), OutOfFolderCommand));
        }

        menu.Add(new RailMenuAction(AppTexts.RailDelete.Format(), new RelayCommand(() => rail.Edit(page, askDelete: true))));
        return menu;
    }
}

/// <summary>A group of runbooks that opens and closes: the team's, or one of the person's folders.</summary>
public sealed partial class RailGroupEntry : RailEntry
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    private readonly RailViewModel rail;

    internal RailGroupEntry(string key, string title, int count, bool isOpen, bool isFolder, RailViewModel rail)
    {
        this.rail = rail;
        Key = key;
        Title = title;
        Count = count;
        IsOpen = isOpen;
        IsFolder = isFolder;
        EditName = title;
        Menu = isFolder
            ? [
                new RailMenuAction(AppTexts.RailRename.Format(), StartRenameCommand),
                new RailMenuAction(AppTexts.RailDeleteFolder.Format(), DeleteCommand),
                new RailMenuAction(AppTexts.RailAddFolder.Format(), new RelayCommand(rail.AddFolder)),
            ]
            : [];
    }

    /// <summary>Its key in the layout.</summary>
    public string Key { get; }

    /// <summary>Its name.</summary>
    public string Title { get; }

    /// <summary>How many runbooks are in it.</summary>
    public int Count { get; }

    /// <summary>The count, shown beside a closed group.</summary>
    public string CountText => Count.ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Whether its runbooks are shown.</summary>
    public bool IsOpen { get; }

    /// <summary>Whether it is one of the person's folders, which can be renamed and deleted.</summary>
    public bool IsFolder { get; }

    /// <summary>Whether its name is being changed.</summary>
    [ObservableProperty]
    public partial bool IsRenaming { get; set; }

    /// <summary>The name being typed.</summary>
    [ObservableProperty]
    public partial string EditName { get; set; }

    [RelayCommand]
    private void Toggle() => rail.Toggle(Key);

    [RelayCommand]
    private void StartRename()
    {
        EditName = Title;
        IsRenaming = true;
    }

    [RelayCommand]
    private void CancelRename()
    {
        IsRenaming = false;
        EditName = Title;
    }

    [RelayCommand]
    private void CommitRename()
    {
        if (!IsRenaming)
        {
            return;
        }

        IsRenaming = false;
        rail.Rename(Title, EditName);
    }

    [RelayCommand]
    private void Delete() => rail.DeleteFolder(Title);
}
