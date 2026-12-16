using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Forms = System.Windows.Forms;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>
/// The mouse and the keyboard, moved and pressed as a person would, with a little time between.
/// Only <see cref="DemoApp"/> uses it, after checking the app has the keyboard and the point.
/// </summary>
internal static class Input
{
    /// <summary>Presses keys as Windows Forms writes them: "+{F10}" is Shift+F10, "^k" Ctrl+K, "{ENTER}" Enter.</summary>
    public static void Keys(string keys)
    {
        Forms.SendKeys.SendWait(keys);
        Thread.Sleep(300);
    }

    /// <summary>Types text as it is, whatever it holds.</summary>
    public static void Type(string text)
    {
        StringBuilder keys = new();
        foreach (char letter in text)
        {
            // These mean something to SendKeys: braced, each is itself.
            _ = "+^%~(){}[]".Contains(letter, StringComparison.Ordinal) ? keys.Append('{').Append(letter).Append('}') : keys.Append(letter);
        }

        Keys(keys.ToString());
    }

    /// <summary>Clicks the left button at a point on the screen.</summary>
    public static void Click(Point at)
    {
        MoveTo(at);
        Thread.Sleep(150);
        Mouse(NativeMethods.MouseLeftDown, at);
        Thread.Sleep(80);
        Mouse(NativeMethods.MouseLeftUp, at);
        Thread.Sleep(400);
    }

    /// <summary>Presses the left button at one point, moves to another in steps, as a hand does, and lets go there.</summary>
    public static void Drag(Point from, Point to)
    {
        MoveTo(from);
        Thread.Sleep(200);
        Mouse(NativeMethods.MouseLeftDown, from);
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
        Mouse(NativeMethods.MouseLeftUp, to);
        Thread.Sleep(600);
    }

    private static void MoveTo(Point at) => Mouse(NativeMethods.MouseMove, at);

    // Absolute points run from 0 to 65535 across every screen, wherever the window is.
    private static void Mouse(uint action, Point at)
    {
        System.Drawing.Rectangle screens = Forms.SystemInformation.VirtualScreen;
        MouseInput mouse = new()
        {
            X = (int)Math.Round((at.X - screens.Left) * 65535 / (screens.Width - 1)),
            Y = (int)Math.Round((at.Y - screens.Top) * 65535 / (screens.Height - 1)),
            Flags = action | NativeMethods.MouseMove | NativeMethods.MouseAbsolute | NativeMethods.MouseVirtualDesk,
        };
        NativeInput[] inputs = [new NativeInput { Type = NativeMethods.InputMouse, Mouse = mouse }];
        if (NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeInput>()) != 1)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Windows did not take the mouse input.");
        }
    }
}
