namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A file offered to be saved: the name suggested, what kind it is, and its text.</summary>
/// <param name="Name">The name suggested, with its extension, such as hunt-20261216-0930.csv.</param>
/// <param name="Kind">The kind, in words, for the dialog's list of types, such as CSV.</param>
/// <param name="Extension">The extension without its dot, such as csv.</param>
/// <param name="Text">What goes in it.</param>
public sealed record FileOffer(string Name, string Kind, string Extension, string Text);

/// <summary>What became of a file offered to be saved.</summary>
public enum SaveOutcome
{
    /// <summary>It was written.</summary>
    Saved,

    /// <summary>The person chose not to save it.</summary>
    Cancelled,

    /// <summary>It could not be written where they chose.</summary>
    Failed,
}

/// <summary>Asks where to save a file, and saves it there. The desktop asks with Windows' own dialog; the tests answer as they are told.</summary>
public interface IFileSaver
{
    /// <summary>Asks where to save the file and writes it.</summary>
    /// <param name="offer">The file.</param>
    /// <returns>What became of it.</returns>
    SaveOutcome Save(FileOffer offer);
}
