using System.Runtime.InteropServices;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>Windows' own input, as a person's hand gives it: UI Automation can press a button, but not drag or type.</summary>
internal static partial class NativeMethods
{
    public const int InputMouse = 0;
    public const int InputKeyboard = 1;
    public const uint MouseMove = 0x0001;
    public const uint MouseLeftDown = 0x0002;
    public const uint MouseLeftUp = 0x0004;
    public const uint MouseAbsolute = 0x8000;
    public const uint KeyUp = 0x0002;
    public const uint KeyUnicode = 0x0004;
    public const int ScreenWidth = 0;
    public const int ScreenHeight = 1;

    [LibraryImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial uint SendInput(uint count, NativeInput[] inputs, int size);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial int GetSystemMetrics(int index);
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeInput
{
    public int Type;
    public InputUnion Data;
}

[StructLayout(LayoutKind.Explicit)]
internal struct InputUnion
{
    [FieldOffset(0)]
    public MouseInput Mouse;

    [FieldOffset(0)]
    public KeyboardInput Keyboard;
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

[StructLayout(LayoutKind.Sequential)]
internal struct KeyboardInput
{
    public ushort Key;
    public ushort Scan;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}
