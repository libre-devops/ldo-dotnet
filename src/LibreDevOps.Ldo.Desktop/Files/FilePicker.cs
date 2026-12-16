using System.Windows;
using LibreDevOps.Ldo.App.Shell;
using Microsoft.Win32;

namespace LibreDevOps.Ldo.Desktop.Files;

/// <summary>Asks which files to open with Windows' own Open dialog over the app's window, several at once.</summary>
public sealed class FilePicker : IFilePicker
{
    /// <inheritdoc />
    public IReadOnlyList<string> PickToOpen(FilePick pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        string patterns = string.Join(';', pick.Patterns);
        OpenFileDialog dialog = new()
        {
            Title = pick.Title,
            Filter = $"{pick.Kind} ({patterns})|{patterns}",
            Multiselect = true,
            CheckFileExists = true,
        };
        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FileNames : [];
    }
}
