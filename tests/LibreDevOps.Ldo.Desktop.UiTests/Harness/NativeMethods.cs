using System.Runtime.InteropServices;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>
/// The one call into Windows itself: .NET has no way to press a mouse button, and a drag needs
/// one held while the mouse moves. Loaded only from System32.
/// </summary>
internal static partial class NativeMethods
{
    public const int InputMouse = 0;
    public const uint MouseMove = 0x0001;
    public const uint MouseLeftDown = 0x0002;
    public const uint MouseLeftUp = 0x0004;
    public const uint MouseVirtualDesk = 0x4000;
    public const uint MouseAbsolute = 0x8000;

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial uint SendInput(uint count, NativeInput[] inputs, int size);
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeInput
{
    public int Type;

    // Windows' INPUT holds a union of mouse, keyboard and hardware input; the mouse's is the
    // largest, so this is the same size (40 bytes on 64-bit), which SendInput checks.
    public MouseInput Mouse;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MouseInput
{
    public int X;
    public int Y;
    public uint Data;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}
