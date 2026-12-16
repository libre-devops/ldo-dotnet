using System.Drawing.Imaging;
using System.IO;
using System.Windows;

namespace LibreDevOps.Ldo.Desktop.UiTests.Harness;

/// <summary>
/// Pictures of the app's window as it is on the screen, kept so a run can be seen afterwards. Only
/// the window's own part of the screen is taken: on a person's own Windows, nothing else of theirs.
/// </summary>
internal static class ScreenShot
{
    /// <summary>The folder pictures go in, under the one LDO_UI_SHOTS names, or the temporary folder.</summary>
    public static string Folder { get; } = Path.Join(Environment.GetEnvironmentVariable("LDO_UI_SHOTS") ?? Path.GetTempPath(), "ui-shots");

    /// <summary>How light a part of the screen looks, on average: 0 for black, 1 for white.</summary>
    /// <param name="area">The part, in the screen's pixels.</param>
    /// <returns>The mean of each pixel's weighted brightness, as stored (not WCAG's linear luminance).</returns>
    public static double Lightness(Rect area)
    {
        using System.Drawing.Bitmap picture = new(Math.Max(1, (int)Math.Round(area.Width)), Math.Max(1, (int)Math.Round(area.Height)));
        using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(picture))
        {
            graphics.CopyFromScreen((int)Math.Round(area.Left), (int)Math.Round(area.Top), 0, 0, picture.Size);
        }

        double sum = 0;
        int count = 0;
        for (int y = 0; y < picture.Height; y += 4)
        {
            for (int x = 0; x < picture.Width; x += 4)
            {
                System.Drawing.Color colour = picture.GetPixel(x, y);
                sum += ((0.2126 * colour.R) + (0.7152 * colour.G) + (0.0722 * colour.B)) / 255;
                count++;
            }
        }

        return sum / count;
    }

    /// <summary>Saves the part of the screen the window covers as a PNG, and says where.</summary>
    /// <param name="window">The window's place on the screen, in its pixels.</param>
    /// <param name="name">What the picture shows, as its file name.</param>
    /// <returns>The file.</returns>
    public static string Save(Rect window, string name)
    {
        int left = (int)Math.Round(window.Left);
        int top = (int)Math.Round(window.Top);
        using System.Drawing.Bitmap picture = new(Math.Max(1, (int)Math.Round(window.Width)), Math.Max(1, (int)Math.Round(window.Height)));
        using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(picture))
        {
            graphics.CopyFromScreen(left, top, 0, 0, picture.Size);
        }

        _ = Directory.CreateDirectory(Folder);
        string file = Path.Join(Folder, $"{name}.png");
        picture.Save(file, ImageFormat.Png);
        return file;
    }
}
