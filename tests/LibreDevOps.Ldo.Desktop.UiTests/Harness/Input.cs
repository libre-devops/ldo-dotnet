using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>The mouse and the keyboard, moved and pressed as a person would, with a little time between.</summary>
internal static class Input
{
    public const ushort Shift = 0x10;
    public const ushort Control = 0x11;
    public const ushort Enter = 0x0D;
    public const ushort Escape = 0x1B;
    public const ushort F10 = 0x79;
    public const ushort K = 0x4B;

    /// <summary>Presses keys together, as Shift and F10 for a menu, and lets them go in turn.</summary>
    public static void Press(params ushort[] keys)
    {
        List<NativeInput> inputs = [];
        foreach (ushort key in keys)
        {
            inputs.Add(Key(key, 0));
        }

        for (int index = keys.Length - 1; index >= 0; index--)
        {
            inputs.Add(Key(keys[index], NativeMethods.KeyUp));
        }

        Send(inputs);
        Thread.Sleep(300);
    }

    /// <summary>Types text into whatever has the keyboard.</summary>
    public static void Type(string text)
    {
        List<NativeInput> inputs = [];
        foreach (char letter in text)
        {
            inputs.Add(Unicode(letter, 0));
            inputs.Add(Unicode(letter, NativeMethods.KeyUp));
        }

        Send(inputs);
        Thread.Sleep(300);
    }

    /// <summary>Clicks the left button at a point on the screen.</summary>
    public static void Click(Point at)
    {
        MoveTo(at);
        Thread.Sleep(150);
        Button(NativeMethods.MouseLeftDown);
        Thread.Sleep(80);
        Button(NativeMethods.MouseLeftUp);
        Thread.Sleep(400);
    }

    /// <summary>Presses the left button at one point, moves to another in steps, as a hand does, and lets go there.</summary>
    public static void Drag(Point from, Point to)
    {
        MoveTo(from);
        Thread.Sleep(200);
        Button(NativeMethods.MouseLeftDown);
        Thread.Sleep(200);
        const int steps = 25;
        for (int step = 1; step <= steps; step++)
        {
            double part = (double)step / steps;
            MoveTo(new Point(from.X + ((to.X - from.X) * part), from.Y + ((to.Y - from.Y) * part)));
            Thread.Sleep(30);
        }

        Thread.Sleep(400);
        MoveTo(to);
        Thread.Sleep(400);
        Button(NativeMethods.MouseLeftUp);
        Thread.Sleep(600);
    }

    private static void MoveTo(Point at)
    {
        // Absolute moves are given in 0 to 65535 across the primary screen.
        double width = NativeMethods.GetSystemMetrics(NativeMethods.ScreenWidth) - 1;
        double height = NativeMethods.GetSystemMetrics(NativeMethods.ScreenHeight) - 1;
        MouseInput move = new()
        {
            X = (int)Math.Round(at.X * 65535 / width),
            Y = (int)Math.Round(at.Y * 65535 / height),
            Flags = NativeMethods.MouseMove | NativeMethods.MouseAbsolute,
        };
        Send([new NativeInput { Type = NativeMethods.InputMouse, Data = new InputUnion { Mouse = move } }]);
    }

    private static void Button(uint flags) =>
        Send([new NativeInput { Type = NativeMethods.InputMouse, Data = new InputUnion { Mouse = new MouseInput { Flags = flags } } }]);

    private static NativeInput Key(ushort key, uint flags) =>
        new() { Type = NativeMethods.InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { Key = key, Flags = flags } } };

    private static NativeInput Unicode(char letter, uint flags) =>
        new() { Type = NativeMethods.InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { Scan = letter, Flags = NativeMethods.KeyUnicode | flags } } };

    private static void Send(List<NativeInput> inputs)
    {
        NativeInput[] all = [.. inputs];
        uint sent = NativeMethods.SendInput((uint)all.Length, all, Marshal.SizeOf<NativeInput>());
        if (sent != all.Length)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Windows took only part of the input.");
        }
    }
}
