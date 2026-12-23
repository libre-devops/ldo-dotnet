using System.Runtime.InteropServices;

namespace LibreDevOps.Ldo.Desktop.Settings;

/// <summary>
/// The Windows package the app runs from, such as the Microsoft Store's MSIX. Started from a
/// folder, as the zip's app is, it has none.
/// </summary>
internal static partial class WindowsPackage
{
    // ERROR_SUCCESS and ERROR_INSUFFICIENT_BUFFER. Started from a folder, the answer is
    // APPMODEL_ERROR_NO_PACKAGE instead.
    private const int Done = 0;
    private const int TooSmall = 122;

    /// <summary>The package's family name, or null when the app does not run from a package.</summary>
    /// <returns>The family name, or null.</returns>
    public static string? FamilyName()
    {
        uint length = 0;
        if (GetCurrentPackageFamilyName(ref length, null) != TooSmall || length == 0)
        {
            return null;
        }

        // The length Windows gives counts the null at the end.
        char[] name = new char[length];
        return GetCurrentPackageFamilyName(ref length, name) == Done && length > 0 ? new string(name, 0, (int)length - 1) : null;
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetCurrentPackageFamilyName(ref uint packageFamilyNameLength, [Out] char[]? packageFamilyName);
}
