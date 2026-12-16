using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>Pictures of the whole screen, kept beside the test results, so a run on CI can be seen afterwards.</summary>
internal static partial class Screen
{
    private const int SourceCopy = 0x00CC0020;

    /// <summary>The folder pictures go in: under the runner's own, or the test results.</summary>
    public static string Folder { get; } = Path.Join(Environment.GetEnvironmentVariable("LDO_UI_SHOTS") ?? Path.GetTempPath(), "ui-shots");

    /// <summary>Saves what is on the screen now as a PNG named for the moment, and says where.</summary>
    /// <param name="name">What the picture shows, as part of its file name.</param>
    /// <returns>The file.</returns>
    public static string Save(string name)
    {
        int width = NativeMethods.GetSystemMetrics(NativeMethods.ScreenWidth);
        int height = NativeMethods.GetSystemMetrics(NativeMethods.ScreenHeight);
        nint screen = GetDC(0);
        nint memory = CreateCompatibleDC(screen);
        nint bitmap = CreateCompatibleBitmap(screen, width, height);
        try
        {
            nint was = SelectObject(memory, bitmap);
            _ = BitBlt(memory, 0, 0, width, height, screen, 0, 0, SourceCopy);
            _ = SelectObject(memory, was);
            BitmapSource picture = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            _ = Directory.CreateDirectory(Folder);
            string file = Path.Join(Folder, $"{name}.png");
            using FileStream stream = File.Create(file);
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(picture));
            encoder.Save(stream);
            return file;
        }
        finally
        {
            _ = DeleteObject(bitmap);
            _ = DeleteDC(memory);
            _ = ReleaseDC(0, screen);
        }
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int ReleaseDC(nint window, nint context);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint CreateCompatibleDC(nint context);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint CreateCompatibleBitmap(nint context, int width, int height);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SelectObject(nint context, nint thing);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint target, int x, int y, int width, int height, nint source, int fromX, int fromY, int operation);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint thing);

    [LibraryImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint context);
}
