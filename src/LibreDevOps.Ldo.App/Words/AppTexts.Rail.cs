using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The rail's words: its sections, groups and the menu on a runbook or a folder.</summary>
public static partial class AppTexts
{
    /// <summary>The section of the day's work.</summary>
    public static readonly TextEntry RailWorkspace = new("rail.section.workspace", "Workspace", kind: TextKind.Label);

    /// <summary>The section of the runbooks.</summary>
    public static readonly TextEntry RailRunbooks = new("rail.section.runbooks", "Runbooks", kind: TextKind.Label);

    /// <summary>The section of the app itself.</summary>
    public static readonly TextEntry RailApp = new("rail.section.app", "App", kind: TextKind.Label);

    /// <summary>The group of the team's runbooks.</summary>
    public static readonly TextEntry RailTeam = new("rail.team", "Team runbooks", kind: TextKind.Label);

    /// <summary>Said of a page pinned to the top.</summary>
    public static readonly TextEntry RailPinned = new("rail.pinned", "Pinned", kind: TextKind.Label);

    /// <summary>Opens or closes a group.</summary>
    public static readonly TextEntry RailToggle = new("rail.toggle", "Expand or collapse", kind: TextKind.Label);

    /// <summary>Pins a runbook.</summary>
    public static readonly TextEntry RailPin = new("rail.pin", "Pin to top", kind: TextKind.Label);

    /// <summary>Unpins a runbook.</summary>
    public static readonly TextEntry RailUnpin = new("rail.unpin", "Unpin", kind: TextKind.Label);

    /// <summary>The menu item that opens one of the person's own runbooks in the builder.</summary>
    public static readonly TextEntry RailEdit = new("rail.edit", "Edit", kind: TextKind.Label);

    /// <summary>The menu item that opens a copy of one of the person's own runbooks in the builder, not saved.</summary>
    public static readonly TextEntry RailCopy = new("rail.copy", "Make a copy", kind: TextKind.Label);

    /// <summary>The menu item that deletes one of the person's own runbooks, once confirmed in the builder.</summary>
    public static readonly TextEntry RailDelete = new("rail.delete", "Delete...", kind: TextKind.Label);

    /// <summary>Moves a runbook into a folder.</summary>
    public static readonly TextEntry RailMoveTo = new("rail.move", "Move to {name}", kind: TextKind.Label);

    /// <summary>Makes a folder and moves the runbook into it.</summary>
    public static readonly TextEntry RailNewFolder = new("rail.folder.new", "Move to new folder", kind: TextKind.Label);

    /// <summary>A new folder's name until it is given one.</summary>
    public static readonly TextEntry RailFolderName = new("rail.folder.name", "New folder", kind: TextKind.Label);

    /// <summary>The menu item on My runbooks and a folder that makes an empty folder.</summary>
    public static readonly TextEntry RailAddFolder = new("rail.folder.add", "New folder", kind: TextKind.Label);

    /// <summary>Takes a runbook out of its folder.</summary>
    public static readonly TextEntry RailOutOfFolder = new("rail.folder.out", "Remove from {name}", kind: TextKind.Label);

    /// <summary>Renames a folder.</summary>
    public static readonly TextEntry RailRename = new("rail.folder.rename", "Rename", kind: TextKind.Label);

    /// <summary>Deletes a folder.</summary>
    public static readonly TextEntry RailDeleteFolder = new("rail.folder.delete", "Delete folder (runbooks are kept)", kind: TextKind.Label);

    /// <summary>Why a folder's name was not taken: another has it.</summary>
    public static readonly TextEntry RailFolderTaken = new("rail.folder.taken", "A folder named {name} already exists.");

    /// <summary>Why a folder's name was not taken: it is empty or too long.</summary>
    public static readonly TextEntry RailFolderBad = new("rail.folder.bad", "Folder name must be 1 to 40 characters.");

    /// <summary>Said when the layout could not be written.</summary>
    public static readonly TextEntry RailNotKept = new("rail.not.kept", "Couldn't save the rail layout. Changes last until the app closes.");
}
