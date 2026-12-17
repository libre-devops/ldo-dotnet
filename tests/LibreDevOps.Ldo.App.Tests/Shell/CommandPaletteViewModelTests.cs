using System.Windows.Input;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class CommandPaletteViewModelTests
{
    private static readonly PaletteItem GoPim = new("Go to PIM", "pages", null, null);
    private static readonly PaletteItem Refresh = new("Refresh PIM roles", "PIM", null, null);
    private static readonly PaletteItem RunChecks = new("Run Windows 11 daily checks", "Windows 11 daily checks", null, null);
    private static readonly PaletteItem SignIn = new("Sign in to Azure", "Azure", null, null);
    private static readonly PaletteItem[] All = [GoPim, Refresh, RunChecks, SignIn];

    [TestMethod]
    [DataRow("", "Go to PIM|Refresh PIM roles|Run Windows 11 daily checks|Sign in to Azure", DisplayName = "nothing typed")]
    [DataRow("pim", "Go to PIM|Refresh PIM roles", DisplayName = "one word")]
    [DataRow("  REFRESH   pim ", "Refresh PIM roles", DisplayName = "words in any case")]
    [DataRow("azure", "Sign in to Azure", DisplayName = "where it is")]
    [DataRow("s", "Sign in to Azure|Go to PIM|Refresh PIM roles|Run Windows 11 daily checks", DisplayName = "names starting with it first")]
    [DataRow("jira", "", DisplayName = "nothing")]
    public void Every_word_typed_must_be_in_an_items_name_or_place_and_those_starting_with_it_come_first(string query, string found) =>
        Assert.AreEqual(found, string.Join('|', CommandPaletteViewModel.Match(All, query).Select(item => item.Name)));

    [TestMethod]
    public void Opening_reads_the_items_afresh_clears_what_was_typed_and_chooses_the_first()
    {
        int reads = 0;
        CommandPaletteViewModel palette = new(() => { reads++; return All; }, _ => { });
        palette.OpenCommand.Execute(null);
        palette.Query = "sign";
        palette.CloseCommand.Execute(null);

        palette.OpenCommand.Execute(null);

        Assert.AreEqual((2, true, string.Empty, 4), (reads, palette.IsOpen, palette.Query, palette.Matches.Count));
        Assert.AreSame(GoPim, palette.Selected);
        SpokenLines.AssertEachSaysWhatItIs(palette);
    }

    [TestMethod]
    public void The_arrows_move_the_choice_and_stop_at_either_end()
    {
        CommandPaletteViewModel palette = Opened(_ => { });

        palette.MoveUpCommand.Execute(null);
        Assert.AreSame(GoPim, palette.Selected);
        palette.MoveDownCommand.Execute(null);
        palette.MoveDownCommand.Execute(null);
        palette.MoveDownCommand.Execute(null);
        palette.MoveDownCommand.Execute(null);
        Assert.AreSame(SignIn, palette.Selected);
        palette.Selected = null;
        palette.MoveDownCommand.Execute(null);
        Assert.AreSame(GoPim, palette.Selected);
    }

    [TestMethod]
    public void Enter_runs_the_chosen_item_a_click_runs_the_one_clicked_and_either_closes_the_palette()
    {
        List<PaletteItem> ran = [];
        CommandPaletteViewModel palette = Opened(ran.Add);
        palette.Query = "run";

        palette.RunCommand.Execute(null);
        palette.OpenCommand.Execute(null);
        palette.RunCommand.Execute(SignIn);

        Assert.AreEqual((false, "Run Windows 11 daily checks|Sign in to Azure"), (palette.IsOpen, string.Join('|', ran.Select(item => item.Name))));
    }

    [TestMethod]
    public void With_nothing_matching_it_says_so_and_enter_does_nothing()
    {
        CommandPaletteViewModel palette = Opened(_ => throw new AssertFailedException("Nothing should run."));

        palette.Query = " jira ";
        palette.MoveDownCommand.Execute(null);

        Assert.AreEqual((false, true, null), (palette.HasMatches, palette.HasNoMatches, palette.Selected));
        Assert.AreEqual("Nothing matches jira.", palette.NoneText);
        Assert.IsFalse(palette.RunCommand.CanExecute(null));
        Assert.IsTrue(palette.IsOpen);
    }

    [TestMethod]
    public void Matching_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => CommandPaletteViewModel.Match(null!, "x"));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => CommandPaletteViewModel.Match(All, null!));
    }

    private static CommandPaletteViewModel Opened(Action<PaletteItem> run)
    {
        CommandPaletteViewModel palette = new(() => All, run);
        palette.OpenCommand.Execute(null);
        return palette;
    }

    internal sealed class Counting : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool Allowed { get; init; } = true;

        public int Runs { get; private set; }

        public bool CanExecute(object? parameter) => Allowed;

        public void Execute(object? parameter) => Runs++;
    }
}
