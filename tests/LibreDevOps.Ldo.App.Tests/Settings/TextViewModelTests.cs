using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class TextViewModelTests
{
    private static readonly string[] Installed = ["Wingdings", "Verdana", "arial", "Consolas", "Segoe UI", "Comic Sans MS"];
    private static readonly string[] TextOrder = ["The app's (Segoe UI Variable)", "Segoe UI", "Verdana", "Arial", "Comic Sans MS", "Consolas", "Wingdings"];
    private static readonly string[] CodeOrder = ["The app's (Cascadia Mono)", "Consolas", "arial", "Comic Sans MS", "Segoe UI", "Verdana", "Wingdings"];

    [TestMethod]
    public void The_apps_own_comes_first_then_fonts_made_for_reading_then_the_rest_in_order()
    {
        TextViewModel text = new(() => Installed);

        Assert.AreEqual(string.Join(" / ", TextOrder), string.Join(" / ", text.TextFonts.Select(font => font.Name)));
        Assert.AreEqual(string.Join(" / ", CodeOrder), string.Join(" / ", text.CodeFonts.Select(font => font.Name)));
        Assert.IsNull(text.TextFonts[0].Family);
    }

    [TestMethod]
    public void The_fonts_on_the_computer_are_read_only_when_a_list_is_first_shown()
    {
        int read = 0;
        TextViewModel text = new(() =>
        {
            read++;
            return Installed;
        });

        Assert.AreEqual(0, read);
        _ = text.TextFonts;
        _ = text.CodeFonts;
        _ = text.TextFonts;
        Assert.AreEqual(1, read);
    }

    [TestMethod]
    public void A_font_kept_is_chosen_and_one_this_computer_no_longer_has_becomes_the_apps_own()
    {
        TextViewModel text = new(() => Installed, textFont: "Verdana", codeFont: "Fira Code");
        List<string> told = [];
        text.PropertyChanged += (_, e) => told.Add(e.PropertyName!);

        Assert.AreEqual("Verdana", text.TextFont.Family);
        Assert.AreEqual("Fira Code", text.CodeFont.Family, "Until the list is shown, it is drawn as kept: Windows sets it in its own.");

        _ = text.CodeFonts;

        Assert.IsNull(text.CodeFont.Family);
        CollectionAssert.Contains(told, nameof(TextViewModel.CodeFont));
        Assert.AreSame(text.TextFonts.Single(font => font.Family == "Verdana"), text.TextFonts.Single(font => font == text.TextFont));
    }

    [TestMethod]
    public void Choosing_a_font_keeps_it_with_the_size()
    {
        List<(string?, string?, int?)> kept = [];
        TextViewModel text = new(() => Installed, size: 120, keep: (textFont, codeFont, size) => kept.Add((textFont, codeFont, size)));

        text.TextFont = text.TextFonts.Single(font => font.Family == "Verdana");
        text.CodeFont = text.CodeFonts.Single(font => font.Family == "Consolas");
        text.CodeFont = null!;

        CollectionAssert.AreEqual(new (string?, string?, int?)[] { ("Verdana", null, 120), ("Verdana", "Consolas", 120) }, kept);
    }

    [TestMethod]
    public void The_size_follows_windows_held_between_the_smallest_and_the_largest()
    {
        TextViewModel text = new(() => []);

        Assert.AreEqual((100, true, "100%"), (text.Size, text.FollowsWindows, text.SizeText));

        text.WindowsSize = 125;
        Assert.AreEqual((125, "As Windows (125%)"), (text.Size, text.WindowsText));

        text.WindowsSize = 225;
        Assert.AreEqual(TextViewModel.Largest, text.Size);
        Assert.IsFalse(text.LargerCommand.CanExecute(null));
        Assert.IsFalse(text.AsWindowsCommand.CanExecute(null), "It follows Windows already.");
    }

    [TestMethod]
    public void Larger_and_smaller_go_to_the_next_tenth_and_as_windows_follows_it_again()
    {
        List<int?> kept = [];
        TextViewModel text = new(() => [], keep: (_, _, size) => kept.Add(size)) { WindowsSize = 125 };

        text.LargerCommand.Execute(null);
        Assert.AreEqual((130, false), (text.Size, text.FollowsWindows));

        text.SmallerCommand.Execute(null);
        text.SmallerCommand.Execute(null);
        Assert.AreEqual(110, text.Size);

        text.AsWindowsCommand.Execute(null);
        Assert.AreEqual((125, true), (text.Size, text.FollowsWindows));
        CollectionAssert.AreEqual(new int?[] { 130, 120, 110, null }, kept);
    }

    [TestMethod]
    public void The_size_stops_at_the_smallest_and_a_size_kept_out_of_bounds_is_held()
    {
        TextViewModel text = new(() => [], size: 40);

        Assert.AreEqual(TextViewModel.Smallest, text.Size);
        Assert.IsFalse(text.SmallerCommand.CanExecute(null));
        Assert.AreEqual(TextViewModel.Largest, new TextViewModel(() => [], size: 999).Size);
    }

    [TestMethod]
    public void It_needs_to_know_how_to_read_the_fonts() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new TextViewModel(null!));

    [TestMethod]
    public void The_sizes_the_views_use_run_from_small_print_to_the_largest_heading()
    {
        Assert.AreEqual(11, TextViewModel.Sizes[0]);
        Assert.AreEqual(32, TextViewModel.Sizes[^1]);
        CollectionAssert.AreEqual(TextViewModel.Sizes.Order().ToArray(), TextViewModel.Sizes.ToArray());
    }
}
