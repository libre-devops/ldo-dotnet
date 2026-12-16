namespace LibreDevOps.Ldo.App.Shell;

/// <summary>Files to be chosen to open: the dialog's title, and the kind of file, in words, with its patterns.</summary>
/// <param name="Title">The dialog's title.</param>
/// <param name="Kind">The kind, in words, for the dialog's list of types.</param>
/// <param name="Patterns">The patterns, such as *.zip and *.xml.</param>
public sealed record FilePick(string Title, string Kind, IReadOnlyList<string> Patterns);

/// <summary>Asks which files to open. The desktop asks with Windows' own dialog; the tests answer as they are told.</summary>
public interface IFilePicker
{
    /// <summary>Asks which files to open.</summary>
    /// <param name="pick">What to ask for.</param>
    /// <returns>The paths chosen, none when the person chose not to.</returns>
    IReadOnlyList<string> PickToOpen(FilePick pick);
}
