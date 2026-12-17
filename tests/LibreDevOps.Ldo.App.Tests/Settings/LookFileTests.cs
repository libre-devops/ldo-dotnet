using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class LookFileTests : IDisposable
{
    private readonly string folder = Path.Join(Path.GetTempPath(), $"ldo-look-{Guid.NewGuid():N}");

    private string File => Path.Join(folder, "local", "look.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void A_look_kept_is_read_back_and_the_folder_is_made_for_it()
    {
        Assert.AreEqual(new Look(), LookFile.Read(File));

        Look look = new(1.3, ThemeChoice.Light, CodeColours.ColourSafe, "Verdana", "Consolas", 130, TimesChoice.Utc);
        Assert.IsTrue(LookFile.Keep(File, look));

        Assert.AreEqual(look, LookFile.Read(File));
        Assert.IsFalse(System.IO.File.Exists(File + ".new"));
        string written = System.IO.File.ReadAllText(File);
        StringAssert.Contains(written, "\"code\": \"colour-safe\"", StringComparison.Ordinal);
        StringAssert.Contains(written, "\"times\": \"utc\"", StringComparison.Ordinal);
        StringAssert.Contains(written, "\"version\": 3", StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_file_from_before_the_theme_keeps_its_zoom_and_has_the_apps_own_colours()
    {
        Write("""{"version":1,"zoom":1.2}""");

        Assert.AreEqual(new Look(1.2, ThemeChoice.System, CodeColours.App), LookFile.Read(File));
    }

    [TestMethod]
    public void A_look_with_the_apps_own_fonts_and_windows_text_size_writes_neither()
    {
        Assert.IsTrue(LookFile.Keep(File, new Look()));

        string text = System.IO.File.ReadAllText(File);
        Assert.DoesNotContain("font", text);
        Assert.DoesNotContain("text_size", text);
        Assert.AreEqual(new Look(), LookFile.Read(File));
    }

    [TestMethod]
    public void Fonts_named_by_nothing_and_a_size_not_a_whole_number_are_the_apps_own()
    {
        Write("""{"text_font":"","code_font":7,"text_size":1.5}""");

        Assert.AreEqual(new Look(), LookFile.Read(File));
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("[1, 2]")]
    [DataRow("""{"zoom":"large","theme":"purple","code":7}""")]
    [DataRow("""{"version":2}""")]
    [DataRow("""{"version":3,"times":"local"}""")]
    [DataRow("""{"version":3,"times":1}""")]
    public void A_file_that_says_nothing_usable_is_the_apps_own_look(string text)
    {
        Write(text);

        Assert.AreEqual(new Look(), LookFile.Read(File));
    }

    [TestMethod]
    public void A_look_that_cannot_be_written_is_not_kept_and_nothing_is_thrown()
    {
        // A file stands where the folder should be.
        _ = Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(Path.Join(folder, "local"), "in the way");

        Assert.IsFalse(LookFile.Keep(File, new Look(1.5)));
    }

    private void Write(string text)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, text);
    }
}
