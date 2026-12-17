using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Tests.Harness;

/// <summary>Draws a view into a picture in memory, with no window, and keeps it as a PNG beside the tests.</summary>
internal sealed class Picture
{
    private readonly byte[] pixels;
    private readonly int width;

    private Picture(byte[] pixels, int width, string path)
    {
        this.pixels = pixels;
        this.width = width;
        Path = path;
    }

    /// <summary>Where the PNG was written.</summary>
    public string Path { get; }

    /// <summary>How many different colours the picture holds. A view that drew nothing holds one.</summary>
    public int Colours
    {
        get
        {
            HashSet<int> seen = [];
            for (int at = 0; at < pixels.Length; at += 4)
            {
                seen.Add(BitConverter.ToInt32(pixels, at));
            }

            return seen.Count;
        }
    }

    /// <summary>Draws a view at a size and saves it under a name, once it has checked what a screen reader is told of it.</summary>
    public static Picture Of(FrameworkElement view, int width, int height, string name)
    {
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));

        // Bindings and templates settle at lower priorities than a test runs at: let them finish.
        view.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        view.UpdateLayout();
        Spoken.Check(view, name);

        RenderTargetBitmap bitmap = new(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        byte[] pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);

        string folder = System.IO.Path.Join(AppContext.BaseDirectory, "screens");
        Directory.CreateDirectory(folder);
        string path = System.IO.Path.Join(folder, name + ".png");
        PngBitmapEncoder encoder = new();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (FileStream file = File.Create(path))
        {
            encoder.Save(file);
        }

        return new Picture(pixels, width, path);
    }

    /// <summary>Gives the colour of one pixel, as red, green and blue in hexadecimal.</summary>
    public string ColourAt(int x, int y)
    {
        int at = ((y * width) + x) * 4;
        return $"#{pixels[at + 2]:x2}{pixels[at + 1]:x2}{pixels[at]:x2}";
    }
}
