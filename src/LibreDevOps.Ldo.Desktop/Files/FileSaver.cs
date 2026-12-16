using System.IO;
using System.Text;
using System.Windows;
using LibreDevOps.Ldo.App.Shell;
using Microsoft.Win32;

namespace LibreDevOps.Ldo.Desktop.Files;

/// <summary>
/// Saves a file where the person chooses, with Windows' own Save dialog over the app's window.
/// The text is written as UTF-8 with a byte order mark, which Excel needs to read anything but
/// ASCII in a CSV.
/// </summary>
public sealed class FileSaver : IFileSaver
{
    private static readonly UTF8Encoding WithMark = new(encoderShouldEmitUTF8Identifier: true);

    /// <inheritdoc />
    public SaveOutcome Save(FileOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        SaveFileDialog dialog = new()
        {
            FileName = offer.Name,
            DefaultExt = "." + offer.Extension,
            Filter = $"{offer.Kind} (*.{offer.Extension})|*.{offer.Extension}",
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return SaveOutcome.Cancelled;
        }

        try
        {
            File.WriteAllText(dialog.FileName, offer.Text, WithMark);
            return SaveOutcome.Saved;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return SaveOutcome.Failed;
        }
    }
}
